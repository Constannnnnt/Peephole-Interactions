import cv2
import numpy as np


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

    # print(T)

    # Normalize the points
    normalized_points = np.dot(np.hstack([points, np.ones((len(points), 1))]), T.T)[
        :, :3
    ]

    return normalized_points, T


# Define source and destination points
src_points = np.array(
    [
        [-0.32140, 0.12330, -0.35999],
        [-0.35541, 0.13103, -0.35876],
        [-0.31787, 0.11558, -0.36063],
        [-0.35397, 0.12922, -0.35706],
        [-0.69076, 0.08406, 0.00931],
        [-0.70842, 0.37634, 0.00238],
        [-0.71054, 0.37842, 0.00900],
        [-0.71093, 0.35398, -0.00834],
        [-0.62227, 0.15598, -0.01531],
        [-0.62039, 0.15067, -0.01657],
        [-0.62843, 0.17134, -0.01270],
        [-0.62160, 0.15419, -0.01560],
        [-0.62093, 0.15226, -0.01610],
        [-0.62143, 0.14893, -0.01792],
        [-0.63079, 0.17564, -0.01174],
        [-0.70923, 0.35346, -0.00901],
    ],
    dtype=np.float32,
)

dst_points = np.array(
    [
        [0.13807, 0.08514, 0.16543],
        [0.15828, 0.07927, 0.19615],
        [0.19164, 0.07861, 0.19277],
        [0.16009, 0.08263, 0.19727],
        [0.49985, -0.24580, 0.02947],
        [0.47788, 0.04926, 0.01390],
        [0.48068, 0.05339, 0.02401],
        [0.57152, -0.03746, -0.00092],
        [0.56857, -0.17775, 0.00184],
        [0.56930, -0.18002, 0.00112],
        [0.56316, -0.16295, 0.00339],
        [0.56894, -0.17858, 0.00174],
        [0.56916, -0.17950, 0.00132],
        [0.56792, -0.18188, -0.00047],
        [0.56026, -0.15732, 0.00512],
        [0.53977, -0.10388, 0.01172],
    ],
    dtype=np.float32,
)

# Use estimateAffine3D to find the transformation matrix
retval, transformation_matrix, inliers = cv2.estimateAffine3D(src_points, dst_points)

print("\nTransformation Matrix without Normalization:")
print(transformation_matrix)

# Add a column of ones to represent homogenous coordinates
src_points_homogeneous = np.column_stack((src_points, np.ones(len(src_points))))

# Apply the transformation matrix to the source points
transformed_points_homogeneous = np.dot(
    transformation_matrix, src_points_homogeneous.T
).T

# Extract the transformed points (ignoring the homogeneous coordinate)
transformed_points = transformed_points_homogeneous[:, :3]

print("\nTransformed Source Points:")
print(transformed_points)

# Calculate the Euclidean distance between transformed points and destination points by row
distances = np.linalg.norm(transformed_points - dst_points, axis=1)
print("\nDistances:")
print(distances)


print("\Overall Error:")
print(np.sum(distances))

# Normalize the points along the rows
src_mean = np.mean(src_points, axis=1, keepdims=True)
src_std = np.std(src_points, axis=1, keepdims=True)
normalized_src_points = (src_points - src_mean) / src_std

dst_mean = np.mean(dst_points, axis=1, keepdims=True)
dst_std = np.std(dst_points, axis=1, keepdims=True)
normalized_dst_points = (dst_points - dst_mean) / dst_std

# Use estimateAffine3D to find the transformation matrix
retval, transformation_matrix, inliers = cv2.estimateAffine3D(
    normalized_src_points, normalized_dst_points
)


"""
I first got the transformation without any normalization and found that there was a scaling issue.
The movement was scalled and not exactly to the point of expected destination point. So, I tried the 
following normalization methods, which then gave me the correct positions.
"""


print("\nTransformation Matrix with Standard Z-score Normalization:")
print(transformation_matrix)

# Apply the transformation matrix to new points
homogeneous_src_points = np.column_stack(
    [normalized_src_points, np.ones((normalized_src_points.shape[0], 1))]
)
homogeneous_transformed_points = np.dot(
    transformation_matrix, homogeneous_src_points.T
).T

# Extract the transformed points (excluding the homogeneous coordinate)
transformed_points = homogeneous_transformed_points[:, :3]

# Denormalize the transformed points
denormalized_transformed_points = (transformed_points * dst_std) + dst_mean

print("\nTransformed Source Points:")
print(denormalized_transformed_points)

# Calculate the Euclidean distance between transformed points and destination points by row
distances = np.linalg.norm(denormalized_transformed_points - dst_points, axis=1)
print("\nDistances:")
print(distances)


print("\Overall Error:")
print(np.sum(distances))

print("\n-------------------------------------------------\n")
# Normalize the points
normalized_src_points, normalization_matrix_src = normalize(src_points)
normalized_dst_points, normalization_matrix_dst = normalize(dst_points)

# Check dimensions of normalized points
# print("Shape of normalized_src_points:", normalized_src_points.shape)
# print("Shape of normalized_dst_points:", normalized_dst_points.shape)

normalized_src_points = np.float32(normalized_src_points)
normalized_dst_points = np.float32(normalized_dst_points)
# Use estimateAffine3D to find the transformation matrix
retval, transformation_matrix_normalized, inliers = cv2.estimateAffine3D(
    normalized_src_points, normalized_dst_points
)

transformation_matrix_normalized_4x4 = np.vstack(
    [transformation_matrix_normalized, [0, 0, 0, 1]]
)

# Denormalize the transformation matrix
transformation_matrix = np.dot(
    np.linalg.inv(normalization_matrix_dst),
    np.dot(transformation_matrix_normalized_4x4, normalization_matrix_src),
)
# Apply the transformation matrix to new points
transformed_points = np.dot(
    np.hstack([src_points, np.ones((len(src_points), 1))]), transformation_matrix.T
)[:, :3]

print("\nTransformation Matrix with Geometric Normalization:")
print(transformation_matrix_normalized_4x4)

print("\nTransformation Matrix with Geometric Normalization (inliners):")

print(np.sum(inliers))

print("\nTransformation Matrix :")
print(transformation_matrix)

print("\nTransformed Source Points:")
print(transformed_points)

# Calculate the Euclidean distance between transformed points and destination points by row
distances = np.linalg.norm(transformed_points - dst_points, axis=1)
print("\nDistances:")
print(distances)

print("\Overall Error:")
print(np.sum(distances))
