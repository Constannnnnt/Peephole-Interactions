import numpy as np
from simpleicp import PointCloud, SimpleICP

# Read point clouds from xyz files into n-by-3 numpy arrays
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

# Create point cloud objects
pc_fix = PointCloud(src_points, columns=["x", "y", "z"])
pc_mov = PointCloud(dst_points, columns=["x", "y", "z"])

# Create simpleICP object, add point clouds, and run algorithm!
icp = SimpleICP()
icp.add_point_clouds(pc_fix, pc_mov)
H, X_mov_transformed, rigid_body_transformation_params, distance_residuals = icp.run(
    max_overlap_distance=1
)

print(H)
