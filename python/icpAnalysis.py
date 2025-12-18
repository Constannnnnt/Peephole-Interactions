import json
import os

import cv2
import numpy as np

# from simpleicp import PointCloud, SimpleICP
import open3d as o3d


def normalize(points):
    # Compute the centroid of the points
    centroid = np.mean(points, axis=0)

    # Compute the average distance from the points to the centroid
    average_distance = np.mean(np.linalg.norm(points - centroid, axis=1))

    # Compute the scale factor
    scale_factor = np.sqrt(3) / average_distance

    # Construct the normalization transformation
    T = np.eye(4)
    T[:3, :3] = np.diag([scale_factor] * 3)
    T[:3, 3] = -scale_factor * centroid

    # Normalize the points
    normalized_points = np.dot(np.hstack([points, np.ones((len(points), 1))]), T.T)[
        :, :3
    ]

    return normalized_points, T


def readJsonFile(filename: str):
    currentPath = os.getcwd()
    filePath = os.path.join(os.getcwd(), filename)

    data = {}
    with open(filePath, "r") as file:
        data = json.load(file)

    return data


def main():
    JsonFile = "MovePointsCloud.json"

    data = readJsonFile(JsonFile)

    # Process the data (replace this with your actual processing logic)
    src = data["src"]
    dst = data["dst"]

    # Convert strings to tuples of floats and then to NumPy array
    src_array = [tuple(map(float, s.strip("()").split(","))) for s in src]
    src_points = np.array(src_array)

    # Convert strings to tuples of floats and then to NumPy array
    dst_array = [tuple(map(float, s.strip("()").split(","))) for s in dst]
    dst_points = np.array(dst_array)

    # Normalize the points
    normalized_src_points, normalization_matrix_src = normalize(src_points)
    normalized_dst_points, normalization_matrix_dst = normalize(dst_points)

    normalized_src_points = np.float32(normalized_src_points)
    normalized_dst_points = np.float32(normalized_dst_points)

    # Convert normalized points to Open3D PointCloud
    pc_fix_open3d = o3d.geometry.PointCloud()
    pc_fix_open3d.points = o3d.utility.Vector3dVector(normalized_src_points)
    pc_fix_open3d.estimate_normals(
        search_param=o3d.geometry.KDTreeSearchParamHybrid(radius=0.01, max_nn=30)
    )

    pc_mov_open3d = o3d.geometry.PointCloud()
    pc_mov_open3d.points = o3d.utility.Vector3dVector(normalized_dst_points)
    pc_mov_open3d.estimate_normals(
        search_param=o3d.geometry.KDTreeSearchParamHybrid(radius=0.01, max_nn=30)
    )

    try:
        # Run ICP with open3d
        result = o3d.pipelines.registration.registration_generalized_icp(
            pc_fix_open3d,
            pc_mov_open3d,
            max_correspondence_distance=0.5,
            estimation_method=o3d.pipelines.registration.TransformationEstimationForGeneralizedICP(),
            criteria=o3d.pipelines.registration.ICPConvergenceCriteria(
                relative_fitness=1e-8,
                relative_rmse=1e-8,
                max_iteration=10000,
            ),
        )
    except Exception as e:
        print(e)

    transformation_matrix = result.transformation

    transformation_matrix = np.dot(
        np.linalg.inv(normalization_matrix_dst),
        np.dot(transformation_matrix, normalization_matrix_src),
    )

    transformed_points = np.dot(
        np.hstack([src_points, np.ones((len(src_points), 1))]),
        transformation_matrix.T,
    )[:, :3]

    distance = np.linalg.norm(transformed_points - dst_points, axis=1)

    avg_distance = np.mean(distance)

    print("error {}".format(avg_distance))


if __name__ == "__main__":
    main()
