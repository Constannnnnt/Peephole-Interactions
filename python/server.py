import json
import math
import os
import queue
import threading
import time

import hid
import numpy as np
import open3d as o3d
from flask import Flask, jsonify, request

# from flask_cors import CORS
from flask_socketio import SocketIO, disconnect, emit
from scipy.signal import find_peaks
from scipy.stats import norm

app = Flask(__name__)
# CORS(app, resources={r"/socket.io/*": {"origins": "*"}})
socketio = SocketIO(app, async_mode="eventlet")
event_queue = queue.Queue()
lock = threading.Lock()
listening_touch = True


def smoothing_factor(t_e, cutoff):
    r = 2 * math.pi * cutoff * t_e
    return r / (r + 1)


def exponential_smoothing(a, x, x_prev):
    return a * x + (1 - a) * x_prev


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


def remove_existing_file(filename: str):
    currentPath = os.getcwd()
    filePath = os.path.join(os.getcwd(), filename)

    try:
        if os.path.exists(filePath):
            os.remove(filePath)
    except:
        print("file deteled error")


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


@app.route("/fit_plane", methods=["POST"])
def fit_plane():
    try:
        # Get data from the Unity program
        data = request.json

        src = data["src"]

        # Convert strings to tuples of floats and then to NumPy array
        src_array = [tuple(map(float, s.strip("()").split(","))) for s in src]
        src_points = np.array(src_array, np.float32)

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

            peaks = np.concatenate(np.where(np.array(filteredList) > 50)).tolist()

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


@socketio.on("onunityconnect")
def handle_unity_connect_async():
    # Start the background task only after the client has connected
    global listening_touch
    if not listening_touch:
        listening_touch = True

    background_thread = threading.Thread(target=detect_touch_task, args=(event_queue,))
    background_thread.daemon = True
    background_thread.start()


@socketio.on("get_touch")
def get_touch():
    while not event_queue.empty():
        event = event_queue.get()
        socketio.emit(event["event"], event.get("data", {}))


@socketio.on("disconnect")
def handle_disconnect():
    print("Client disconnected")
    global listening_touch
    listening_touch = False
    # global listening_touch
    # listening_touch = False
    disconnect()


if __name__ == "__main__":
    # print("Before detect_touch_task")

    # print("After detect_touch_task")
    socketio.run(app, debug=True)
