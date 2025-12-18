import argparse
import ast
import csv
import datetime
import json
import math
import os
import queue
import threading
import time

import hid
import numpy as np
import open3d as o3d
import pyransac3d as pyrsc
import quaternion
import smallestenclosingcircle
from flask import Flask, jsonify, request

# from flask_cors import CORS
from flask_socketio import SocketIO, disconnect, emit
from scipy.optimize import least_squares, minimize
from scipy.signal import find_peaks
from scipy.spatial.transform import Rotation as R
from scipy.stats import norm
from sklearn.decomposition import PCA


class OneEuroFilter:
    def __init__(self, t0, x0, dx0=0.0, min_cutoff=1.0, beta=0.0, d_cutoff=1.0):
        """Initialize the one euro filter."""
        # The parameters.
        self.min_cutoff = float(min_cutoff)
        self.beta = float(beta)
        self.d_cutoff = float(d_cutoff)
        # Previous values.
        self.x_prev = float(x0)
        self.dx_prev = float(dx0)
        self.t_prev = float(t0)

    def __call__(self, t, x):
        """Compute the filtered signal."""
        t_e = t - self.t_prev
        if t_e < 0.0000000001:
            t_e = 0.001

        # The filtered derivative of the signal.
        a_d = smoothing_factor(t_e, self.d_cutoff)
        dx = (x - self.x_prev) / t_e
        dx_hat = exponential_smoothing(a_d, dx, self.dx_prev)

        # The filtered signal.
        cutoff = self.min_cutoff + self.beta * abs(dx_hat)
        a = smoothing_factor(t_e, cutoff)
        x_hat = exponential_smoothing(a, x, self.x_prev)

        # Memorize the previous values.
        self.x_prev = x_hat
        self.dx_prev = dx_hat
        self.t_prev = t

        return x_hat


def remove_existing_file(filename: str):
    currentPath = os.getcwd()
    filePath = os.path.join(os.getcwd(), filename)
    try:
        if os.path.exists(filePath):
            f = open(filePath)
            if f.closed:
                os.remove(filePath)
    except Exception as error:
        print("An error occurred:", type(error).__name__)


class CSVWriter:
    def __init__(self, filename):
        self.filename = filename
        remove_existing_file(filename)
        self.file = open(self.filename, "w", encoding="utf8")
        self.writer = csv.writer(
            self.file,
            delimiter=",",
            quotechar='"',
            quoting=csv.QUOTE_ALL,
            lineterminator="\n",
        )

    def close(self):
        self.file.close()

    def write(self, *args):
        self.writer.writerow(args)


app = Flask(__name__)
# CORS(app, resources={r"/socket.io/*": {"origins": "*"}})
socketio = SocketIO(app, async_mode="eventlet")
event_queue = queue.Queue()
lock = threading.Lock()
listening_touch = True
is_tablet_connected = False

current_datetime = datetime.datetime.now()
formatted_datetime = current_datetime.strftime("%Y-%m-%d-%H-%M-%S")

tablet_writer = None
unity_writer = None
tablet_calibration_info = dict()


def smoothing_factor(t_e, cutoff):
    r = 2 * math.pi * cutoff * t_e
    return r / (r + 1)


def exponential_smoothing(a, x, x_prev):
    return a * x + (1 - a) * x_prev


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


def save_data(data: dict, filename: str):
    currentPath = os.getcwd()
    filePath = os.path.join(os.getcwd(), filename)
    with open(filePath, "w") as json_file:
        json.dump(data, json_file, indent=4)


@app.route("/compute_transformation_matrix", methods=["POST"])
def compute_transformation_matrix():
    try:
        # Get data from the Unity program
        data = request.json

        ### Save the data for analysing
        # JsonFile = "MovePointsCloud.json"
        # removeExistingFile(JsonFile)
        # saveData(data, JsonFile)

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

        normalized_src_points = np.float64(normalized_src_points)
        normalized_dst_points = np.float64(normalized_dst_points)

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

        axis_deviation = np.mean(np.abs(transformed_points - dst_points), axis=0)

        # Convert NumPy array to dictionary
        matrix_dict = {
            "matrix": transformation_matrix.tolist(),
            "distance": [[avg_distance]],
            "axisOffset": [axis_deviation.tolist()],
        }

        # # Convert dictionary to a JSON-formatted string
        # process_data = json.dumps(matrix_dict)
        # Return the processed data to the Unity program
        return jsonify(matrix_dict)

    except Exception as e:
        return jsonify({"error": str(e)})


# Objective function to minimize (residuals)
def objective_sphere(params, points, center_radius, dirs, radius_points):
    xp, yp, zp, r = params

    center = (
        np.array([xp, yp, zp])
        + dirs * center_radius
        + np.outer(radius_points, np.array([0, 1.0, 0]))
    )

    distances = np.linalg.norm(points - center, axis=1) - r
    sum_squared_distances = np.sum(distances**2)
    return sum_squared_distances


@app.route("/model_sphere", methods=["POST"])
def model_sphere():
    try:
        data = request.json
        src = data["src"]

        # Convert strings to tuples of floats and then to NumPy array
        src_array = [tuple(map(float, s.strip("()").split(","))) for s in src]
        src_points = np.array(src_array, np.float64)

        center = data["center"]
        center_array = [tuple(map(float, s.strip("()").split(","))) for s in center]
        center_points = np.array(center_array, np.float64)

        direction = data["dir"]
        direction_array = [
            tuple(map(float, s.strip("()").split(","))) for s in direction
        ]
        direction_points = np.array(direction_array, np.float64)

        center_points_xz = center_points[:, [0, 2]]
        center_x, center_y, center_radius = smallestenclosingcircle.make_circle(
            center_points_xz
        )
        center_mean = np.mean(center_points, axis=0)
        new_center = np.array([center_x, center_mean[1], center_y])

        distance = data["radius"]
        distance_array = [tuple(map(float, s.strip("()").split(","))) for s in distance]
        distance_points = np.array(distance_array, np.float64)
        distance_mean = np.mean(distance_points)

        immediate_origin = center_points + np.outer(
            distance_points, np.array([0, 1.0, 0])
        )

        radius = 0.02  # np.mean(np.linalg.norm(src_points - immediate_origin, axis=1))

        # sph = pyrsc.Sphere()
        # center, radius, inliers = sph.fit(src_points, thresh=0.001, maxIteration=2000)
        initial_guess = np.concatenate([new_center, [radius]])

        print(initial_guess)

        result = minimize(
            objective_sphere,
            initial_guess,
            args=(
                src_points,
                center_radius,
                direction_points,
                distance_points,
            ),
            method="L-BFGS-B",
        )
        print(result)

        if result.success and result.x[3] < 0.1:
            converage = 1
            print(converage)
            print(result.x)
            print(result.fun)

            sphere_dict = {
                "params": [result.x.tolist()],
                "converage": [[converage]],
                "fun": [[result.fun]],
            }

            return sphere_dict
        else:
            sphere_dict = {
                "params": [[0, 0, 0, 0]],
                "converage": [[0]],
                "fun": [[1]],
            }

        return sphere_dict

    except Exception as e:
        return jsonify({"error": str(e)})


def quaternion_to_rotation_matrix(Qa):
    return tf.linalg.quaternion_matrix(Qa)


def objective_vector(Params, Pa, Pb, Qa, N):
    """_summary_

    Args:
        Params (np.array): Parameters to be optimized
        Pa (np.array): global position of a rigid body (i.e fingertop marker)
        Pb (np.array): global position of a touch position (i.e. fingertip)
        Qa (np.array): global quaternion of a rigid body (i.e fingertop marker)
        N (np.array): normal of the rigid body (i.e. fingertop marker)

    Returns:
        np.array: _R is a 3x3 rotation matrix, _S is a scalar
    """

    cost = 0
    _R = Params[:9]
    _s = Params[9]
    _R = _R.reshape(3, 3)
    for i in range(len(Pa)):
        # local_up = R.from_quat(Qa[i]).inv().apply(N[i])
        # local = Pb[i] - Pa[i]
        # rotated_up = np.dot(_R, local_up)
        # cost += np.linalg.norm(local - _s * rotated_up) ** 2
        global_dir = Pb[i] - Pa[i]
        local_dir = R.from_quat(Qa[i]).inv().apply(global_dir)

        rotated_normal = np.dot(_R, N[i])
        cost += np.linalg.norm(local_dir - _s * rotated_normal) ** 2
    return cost
    # cost = 0
    # _R = Params[:9]
    # _s = Params[9]
    # _R = _R.reshape(3, 3)
    # # transformed_positions = np.array([p + M.dot(q)[:3] for p, q in zip(markers, quats)])
    # # # print(transformed_positions)
    # # error = np.sum(np.linalg.norm(transformed_positions - touches, axis=1) ** 2)
    # # # print(error)
    # # return error
    # # error = 0
    # for i in range(len(Pa)):
    #     # Extract rotation matrix from quaternion
    #     # rotation_matrix = R.from_quat(Qa[i]).as_matrix()
    #     rotation_matrix = R.from_quat(Qa[i]).as_matrix()
    #     up = rotation_matrix[:, 1]

    #     local = Pb[i] - Pa[i]

    #     rotated_up = _s * np.dot(_R, up)

    #     cost += np.linalg.norm(local - rotated_up) ** 2
    #     # # Construct the local transformation matrix
    #     # transformed_position = np.dot(rotation_matrix, V) + Pa[i]
    #     # # Calculate the error
    #     # cost += np.linalg.norm(transformed_position - Pb[i]) ** 2

    # # return error

    # return cost

    # # Convert quaternion to rotation matrix
    # rotation_matrix = quaternion_to_rotation_matrix(Qa)
    # # Calculate the transformed positions
    # distances = Pa + tf.matmul(rotation_matrix, V) - Pb
    # return tf.reduce_sum(distances**2)


@app.route("/compute_vector", methods=["POST"])
def compute_vector():
    try:
        data = request.json
        src = data["src"]
        touch = data["touch"]
        quat = data["dir"]
        normal = data["normal"]

        # Convert strings to tuples of floats and then to NumPy array
        src_array = [tuple(map(float, s.strip("()").split(","))) for s in src]
        src_points = np.array(src_array, np.float64)

        touch_array = [tuple(map(float, s.strip("()").split(","))) for s in touch]
        touch_points = np.array(touch_array, np.float64)

        quat_array = [tuple(map(float, s.strip("()").split(","))) for s in quat]
        quat_points = np.array(quat_array, np.float64)

        normal_array = [tuple(map(float, s.strip("()").split(","))) for s in normal]
        normal_points = np.array(normal_array, np.float64)

        params = np.random.rand(10)

        result = minimize(
            objective_vector,
            params,
            args=(src_points, touch_points, quat_points, normal_points),
            method="Powell",
            tol=1e-6,
            options={"maxiter": 100000},
        )

        print(result)

        _R = result.x[:9]
        _s = result.x[9]

        if result.success:
            converage = 1

            ret_dict = {
                "matrix": [result.x.tolist()],
                "scale": [[_s]],
                "converage": [[converage]],
                "fun": [[result.fun]],
            }

            return ret_dict
        else:
            ret_dict = {
                "matrix": [[0, 0, 0, 0]],
                "scale": [[0]],
                "converage": [[0]],
                "fun": [[1]],
            }

            return ret_dict

    except Exception as e:
        return jsonify({"error": str(e)})


@app.route("/fit_plane", methods=["POST"])
def fit_plane():
    try:
        # Get data from the Unity program
        data = request.json

        src = data["src"]

        # Convert strings to tuples of floats and then to NumPy array
        src_array = [tuple(map(float, s.strip("()").split(","))) for s in src]
        src_points = np.array(src_array, np.float64)

        # Convert normalized points to Open3D PointCloud
        pc_fix_open3d = o3d.geometry.PointCloud()
        pc_fix_open3d.points = o3d.utility.Vector3dVector(src_points)

        # Fit a plane using Open3D's plane fitting function
        plane_model, inliers = pc_fix_open3d.segment_plane(
            distance_threshold=0.001, ransac_n=50, num_iterations=1000
        )

        # Extract plane parameters
        plane_normal = plane_model[0:3]
        plane_center = np.mean(src_points[inliers], axis=0)
        accuracy = len(inliers) / (len(src_array) * 1.0)

        print(accuracy)

        plane_dict = {
            "normal": [plane_normal.tolist()],
            "center": [plane_center.tolist()],
            "accuracy": [[accuracy]],
        }

        # # Convert dictionary to a JSON-formatted string
        # process_data = json.dumps(matrix_dict)
        # Return the processed data to the Unity program
        return jsonify(plane_dict)

    except Exception as e:
        return jsonify({"error": str(e)})


def thresholding_algo(y, lag, threshold, influence):
    """Z-Scores peak Detection

    Args:
        y (_type_): _description_
        lag (_type_): _description_
        threshold (_type_): _description_
        influence (_type_): _description_

    Returns:
        _type_: _description_
    """
    signals = np.zeros(len(y))
    filteredY = np.array(y)
    avgFilter = [0] * len(y)
    stdFilter = [0] * len(y)
    avgFilter[lag - 1] = np.mean(y[0:lag])
    stdFilter[lag - 1] = np.std(y[0:lag], ddof=1)
    for i in range(lag, len(y)):
        if abs(y[i] - avgFilter[i - 1]) > threshold * stdFilter[i - 1]:
            if y[i] > avgFilter[i - 1]:
                signals[i] = 1
            else:
                signals[i] = -1

            filteredY[i] = influence * y[i] + (1 - influence) * filteredY[i - 1]
            avgFilter[i] = np.mean(filteredY[(i + 1 - lag) : (i + 1)])
            stdFilter[i] = np.std(filteredY[(i + 1 - lag) : (i + 1)], ddof=1)
        else:
            signals[i] = 0
            filteredY[i] = y[i]
            avgFilter[i] = np.mean(filteredY[(i + 1 - lag) : (i + 1)])
            stdFilter[i] = np.std(filteredY[(i + 1 - lag) : (i + 1)], ddof=1)

    return dict(
        signals=np.asarray(signals),
        avgFilter=np.asarray(avgFilter),
        stdFilter=np.asarray(stdFilter),
    )


def emit_touch_signals(signals, flag_signals, event_queue):
    for signal in signals:
        flag = False
        for idx in range(len(flag_signals)):
            if abs(flag_signals[idx] - signal) <= 1:
                flag = True
                flag_signals[idx] = signal

        if not flag:
            # every time a new signal is appened, then emits this signal
            event_queue.put(
                {"event": "touch", "data": f"Touch event received at {time.time()}"}
            )
            flag_signals.append(signal)


def merge_peaks(arr, threshold=5):
    result = []
    current_group = []

    reserved_arr = arr[::-1]
    for num in reserved_arr:
        if not current_group or abs(num - current_group[-1]) <= threshold:
            current_group.append(num)
        else:
            result.append(max(current_group))
            current_group = [num]

    # Append the last group
    if current_group:
        result.append(max(current_group))

    result = result[::-1]
    return result


def detect_touch_task(event_queue):
    vendor_id = 0x2341  # Replace with your actual vendor ID
    product_id = 0x8054  # Replace with your actual product ID
    # Find and open the HID device
    device = hid.device()
    device.open(vendor_id, product_id)
    device.set_nonblocking(1)

    # The filtered signal
    min_cutoff = 0.006
    beta = 0.001
    one_euro_filter = OneEuroFilter(0, 0, min_cutoff=min_cutoff, beta=beta)

    lag = 30
    threshold = 4
    influence = 0
    amplitude_threshold = 0.1

    filteredQueue = queue.Queue(maxsize=300)

    touch_signals = []

    global listening_touch

    while listening_touch:
        dataRaw = device.read(2)  # Adjust the buffer size as needed
        if len(dataRaw) < 2:
            continue
        data = (dataRaw[0] << 8) + dataRaw[1]

        if data:
            # Process the received data
            data -= 11
            d = one_euro_filter(time.time() * 1000, data)

            filteredQueue.put(d)

            filteredList = list(filteredQueue.queue)

            peaks = np.concatenate(np.where(np.array(filteredList) > 75)).tolist()

            merged_peaks = merge_peaks(peaks)
            if len(merged_peaks) != 0:
                emit_touch_signals(merged_peaks, touch_signals, event_queue)
                touch_signals = list(filter(lambda x: x != 0, touch_signals))
            # if len(filteredList) >= lag:
            #     result = thresholding_algo(
            #         filteredList, lag=lag, threshold=threshold, influence=influence
            #     )
            #     # these will produce the indexes for the peaks
            #     peaks = np.concatenate(np.where(np.abs(filteredList) > 5)).tolist()

            #     merged_peaks = merge_peaks(peaks)

            #     if len(merged_peaks) != 0:
            #         emit_touch_signals(merged_peaks, touch_signals, event_queue)
            #     elif len(touch_signals) > 0:
            #         touch_signals.clear()

            if filteredQueue.full():
                filteredQueue.get()
        # Sleep for a while before the next computation

    print("Exit listening to touch events")


@socketio.on("connect")
def handle_connect():
    print("Client connected")


@socketio.on("ontouchcalibrateconnect")
def handle_mobile_calibrate_connect_async():
    print("Touch Calibrate Connected")


@socketio.on("ontouchcalibratedisconnect")
def handle_mobile_calibrate_disconnect_async():
    print("Touch Calibrate Disconnected")


@socketio.on("MMove")
def handle_mobile_calibrate(data):
    # This is set to ground Truth
    socketio.emit("calibrate", data)


@socketio.on("ontouchtestconnect")
def handle_mobile_connect_async():

    global tablet_calibration_info

    tablet_calibration_info["calibrated"] = False
    tablet_calibration_info["corner1"] = ""
    tablet_calibration_info["corner2"] = ""
    tablet_calibration_info["corner3"] = ""
    tablet_calibration_info["corner4"] = ""
    tablet_calibration_info["cornerCounter"] = 0

    global is_tablet_connected

    is_tablet_connected = True


@socketio.on("ontouchtestdisconnect")
def handle_mobile_disconnect_async():
    print("Mobile Device Disconnected")
    global is_tablet_connected

    global tablet_writer
    if tablet_writer:
        tablet_writer.close()

    is_tablet_connected = False


@socketio.on("onunityconnect")
def handle_unity_connect_async():
    # Start the background task only after the client has connected
    global listening_touch
    global is_tablet_connected
    if not listening_touch:
        listening_touch = True

    background_thread = threading.Thread(target=detect_touch_task, args=(event_queue,))
    background_thread.daemon = True
    background_thread.start()


@socketio.on("onunitydisconnect")
def handle_unity_connect_async():
    global listening_touch
    listening_touch = False
    global is_tablet_connected
    global unity_writer
    if is_tablet_connected and unity_writer:
        unity_writer.close()


@socketio.on("penMark")
def handle_pen_mark(touch):
    global tablet_calibration_info
    global is_tablet_connected
    if not tablet_calibration_info["calibrated"] and is_tablet_connected:
        parsed_touch = ast.literal_eval(touch)
        if parsed_touch["eventType"] in tablet_calibration_info:
            tablet_calibration_info[parsed_touch["eventType"]] = parsed_touch["touch"]
            tablet_calibration_info["cornerCounter"] += 1


@socketio.on("penMarkEnd")
def handle_pen_mark_end():
    global tablet_calibration_info
    global tablet_writer
    global unity_writer
    tablet_calibration_info["calibrated"] = True
    tablet_writer.write(time.time(), tablet_calibration_info)
    unity_writer.write(time.time(), tablet_calibration_info)


@socketio.on("penMarkReset")
def handle_pen_mark_reset():
    global tablet_calibration_info
    global is_tablet_connected
    if is_tablet_connected:
        tablet_calibration_info["calibrated"] = False
        tablet_calibration_info["cornerCounter"] = 0


@socketio.on("QTouch")
def handle_quest_touch(touch):
    global is_tablet_connected
    global tablet_calibration_info
    if is_tablet_connected and tablet_calibration_info["calibrated"]:
        unity_writer.write(time.time(), touch)


@socketio.on("MTouch")
def handle_mobile_touch(data):
    # This is set to ground Truth
    if is_tablet_connected and tablet_calibration_info["calibrated"]:
        if data["event"] == "DOWN":
            tablet_writer.write(time.time(), json.dumps(data))


@socketio.on("get_touch")
def get_touch():
    while not event_queue.empty():
        event = event_queue.get()
        socketio.emit(event["event"], event.get("data", {}))


@socketio.on("disconnect")
def handle_disconnect():
    print("Client disconnected")

    # global listening_touch
    # listening_touch = False

    # Close the queue and ignore the last Mtouch because that is the one to close the application


if __name__ == "__main__":
    # print("Before detect_touch_task")
    parser = argparse.ArgumentParser(description="Create a flask socketio server.")
    parser.add_argument(
        "--host_serve",
        action="store_true",
    )
    parser.add_argument("--area", default=0)
    args = parser.parse_args()
    tablet_writer = CSVWriter("tablet" + str(args.area) + ".csv")
    unity_writer = CSVWriter("unity" + str(args.area) + ".csv")
    if args.host_serve:
        socketio.run(app, host="192.168.0.244", debug=True)
    else:
        # print("After detect_touch_task")
        socketio.run(app, debug=True)
