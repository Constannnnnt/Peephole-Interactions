import argparse
import threading
import time

import eventlet
import natnetclient as natnet
import numpy as np
from flask import Flask, jsonify, request
from flask_socketio import SocketIO, disconnect, emit
from pynput import keyboard
from scipy.optimize import least_squares, minimize
from scipy.spatial.transform import Rotation as R

app = Flask(__name__)
socketio = SocketIO(app, async_mode="eventlet")
optiTrack_client = natnet.NatClient(
    client_ip="127.0.0.1", data_port=1511, comm_port=1510
)


is_connected = False
is_calibrated = False
is_plane_created = False

touches = np.array(np.zeros(3))
quats = np.array(np.zeros(4))
markers = np.array(np.zeros(3))
normals = np.array(np.zeros(3))
corners = dict()
calibrate_plane_dims = dict()
calibrate_plane_dirs = dict()
V_optimized = np.zeros(3)
count = 0


def calculate_normal(v1, v2, v3):
    # Calculate vectors representing two edges of the triangle
    edge1 = v2 - v1
    edge2 = v3 - v1

    # Calculate the cross product of the edges
    normal = np.cross(edge1, edge2)

    # Normalize the resulting vector to get the unit normal
    normal /= np.linalg.norm(normal)

    return normal


def convertTouch3D(x, y, calibrate_plane_dims, calibrate_plane_dirs, corners):
    x_pc = x / 2560.0
    y_pc = y / 1600.0

    pos1 = (
        corners["corner0"]
        + calibrate_plane_dirs["top_left_2_top_right"]
        * calibrate_plane_dims["width1"]
        * x_pc
        + calibrate_plane_dirs["top_left_2_bottom_left"]
        * calibrate_plane_dims["height1"]
        * y_pc
    )

    pos2 = (
        corners["corner2"]
        + calibrate_plane_dirs["bottom_left_2_bottom_right"]
        * calibrate_plane_dims["width2"]
        * x_pc
        - calibrate_plane_dirs["top_left_2_bottom_left"]
        * calibrate_plane_dims["height1"]
        * (1 - y_pc)
    )

    pos3 = (
        corners["corner1"]
        - calibrate_plane_dirs["top_left_2_top_right"]
        * calibrate_plane_dims["width1"]
        * (1 - x_pc)
        + calibrate_plane_dirs["top_right_2_bottom_right"]
        * calibrate_plane_dims["height2"]
        * y_pc
    )

    pos4 = (
        corners["corner3"]
        - calibrate_plane_dirs["bottom_left_2_bottom_right"]
        * calibrate_plane_dims["width2"]
        * (1 - x_pc)
        - calibrate_plane_dirs["top_right_2_bottom_right"]
        * calibrate_plane_dims["height2"]
        * (1 - y_pc)
    )

    ret = (pos1 + pos2 + pos3 + pos4) / 4

    return ret


def convertTouch2D(point, calibrate_plane_dims, calibrate_plane_dirs, corners):
    x, y, z = point

    x0_pc = (
        np.dot(point - corners["corner0"], calibrate_plane_dirs["top_left_2_top_right"])
        / calibrate_plane_dims["width1"]
    )
    y0_pc = (
        np.dot(
            point - corners["corner0"], calibrate_plane_dirs["top_left_2_bottom_left"]
        )
        / calibrate_plane_dims["height1"]
    )

    x1_pc = (
        1.0
        - np.dot(
            point - corners["corner1"], -calibrate_plane_dirs["top_left_2_top_right"]
        )
        / calibrate_plane_dims["width1"]
    )
    y1_pc = (
        np.dot(
            point - corners["corner1"], calibrate_plane_dirs["top_right_2_bottom_right"]
        )
        / calibrate_plane_dims["height2"]
    )

    x2_pc = (
        np.dot(
            point - corners["corner2"],
            calibrate_plane_dirs["bottom_left_2_bottom_right"],
        )
        / calibrate_plane_dims["width2"]
    )
    y2_pc = (
        1.0
        - np.dot(
            point - corners["corner2"], -calibrate_plane_dirs["top_left_2_bottom_left"]
        )
        / calibrate_plane_dims["height1"]
    )

    x3_pc = (
        1.0
        - np.dot(
            point - corners["corner3"],
            -calibrate_plane_dirs["bottom_left_2_bottom_right"],
        )
        / calibrate_plane_dims["width2"]
    )
    y3_pc = (
        1.0
        - np.dot(
            point - corners["corner3"],
            -calibrate_plane_dirs["top_right_2_bottom_right"],
        )
        / calibrate_plane_dims["height2"]
    )

    x_pc = (x0_pc + x1_pc + x2_pc + x3_pc) / 4
    y_pc = (y0_pc + y1_pc + y2_pc + y3_pc) / 4

    return (x_pc * 2560, y_pc * 1600)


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


def compute_vector(Pb, Qa, Pa, N):
    params = np.ones(10)

    result = minimize(
        objective_vector,
        params,
        args=(Pa, Pb, Qa, N),
        method="Powell",
        tol=1e-6,
        options={"maxiter": 100000},
    )

    print(result)

    return np.array(result.x.tolist())


@socketio.on("MMove")
def handle_mobile_calibrate(data):
    global is_connected, is_plane_created, is_calibrated, optiTrack_client, corners, calibrate_plane_dims, calibrate_plane_dirs
    global touches, quats, markers, normals, V_optimized

    if not is_calibrated and is_plane_created:
        fingertop = optiTrack_client.rigid_bodies["Fingertop"]
        fingertop_pos = np.array(
            [fingertop.position.x, fingertop.position.y, fingertop.position.z]
        )
        fingertop_rotation = np.array(
            [
                fingertop.quaternion.x,
                fingertop.quaternion.y,
                fingertop.quaternion.z,
                fingertop.quaternion.w,
            ]
        )

        fingerMarkers = optiTrack_client.rigid_bodies["Fingertop"].markers

        normal = calculate_normal(
            np.array(
                [
                    fingerMarkers[0].position.x,
                    fingerMarkers[0].position.y,
                    fingerMarkers[0].position.z,
                ]
            ),
            np.array(
                [
                    fingerMarkers[1].position.x,
                    fingerMarkers[1].position.y,
                    fingerMarkers[1].position.z,
                ]
            ),
            np.array(
                [
                    fingerMarkers[2].position.x,
                    fingerMarkers[2].position.y,
                    fingerMarkers[2].position.z,
                ]
            ),
        )

        touch_pos = convertTouch3D(
            data["x"], data["y"], calibrate_plane_dims, calibrate_plane_dirs, corners
        )

        touches = np.vstack((touches, touch_pos))
        quats = np.vstack((quats, fingertop_rotation))
        markers = np.vstack((markers, fingertop_pos))
        normals = np.vstack((normals, normal))

        if markers.shape[0] >= 600:
            touches = np.delete(touches, [0], axis=0)
            quats = np.delete(quats, [0], axis=0)
            markers = np.delete(markers, [0], axis=0)
            normals = np.delete(normals, [0], axis=0)

            # do the calibration
            print("Computing")
            V_optimized = compute_vector(touches, quats, markers, normals)
            print("Computation Done")

            is_calibrated = True

    elif is_calibrated and is_plane_created:
        fingertop = optiTrack_client.rigid_bodies["Fingertop"]
        fingertop_pos = np.array(
            [fingertop.position.x, fingertop.position.y, fingertop.position.z]
        )
        fingertop_rotation = np.array(
            [
                fingertop.quaternion.x,
                fingertop.quaternion.y,
                fingertop.quaternion.z,
                fingertop.quaternion.w,
            ]
        )

        fingerMarkers = optiTrack_client.rigid_bodies["Fingertop"].markers

        normal = calculate_normal(
            np.array(
                [
                    fingerMarkers[0].position.x,
                    fingerMarkers[0].position.y,
                    fingerMarkers[0].position.z,
                ]
            ),
            np.array(
                [
                    fingerMarkers[1].position.x,
                    fingerMarkers[1].position.y,
                    fingerMarkers[1].position.z,
                ]
            ),
            np.array(
                [
                    fingerMarkers[2].position.x,
                    fingerMarkers[2].position.y,
                    fingerMarkers[2].position.z,
                ]
            ),
        )

        #  global_dir = Pb[i] - Pa[i]
        # local_dir = R.from_quat(Qa[i]).inv().apply(global_dir)

        # rotated_normal = np.dot(_R, N[i])
        # cost += np.linalg.norm(local_dir - _s * rotated_normal) ** 2

        _R = V_optimized[:9].reshape(3, 3)
        _s = V_optimized[9]

        rotated_normal = _s * np.dot(_R, normal)
        global_dir = np.dot(R.from_quat(fingertop_rotation).as_matrix(), rotated_normal)

        transformed_point = fingertop_pos + global_dir

        touch = convertTouch2D(
            transformed_point, calibrate_plane_dims, calibrate_plane_dirs, corners
        )

        ttouch = {"x": touch[0], "y": touch[1]}

        socketio.emit("TTouch", ttouch)


@socketio.on("onconnect")
def handle_connect_async():
    # Start the background task only after the client has connected
    global is_connected, is_plane_created, is_calibrated, optiTrack_client, corners, calibrate_plane_dims, calibrate_plane_dirs
    if not is_connected:
        is_connected = True

    # background_thread = threading.Thread(target=tracking_markers, args=(event_queue,))
    # background_thread = threading.Thread(
    #     target=tracking_markers,
    #     args=(
    #         optiTrack_client,
    #         corners,
    #         calibrate_plane_dims,
    #         calibrate_plane_dirs,
    #     ),
    # )
    # background_thread.daemon = True
    # background_thread.start()


@socketio.on("ondisconnect")
def handle_connect_async():
    is_connected = False


def on_press(key):
    global count, corners, optiTrack_client, calibrate_plane_dims, calibrate_plane_dirs, is_plane_created
    # Acquire the lock before printing
    if key == keyboard.Key.space:
        if count < 4:
            pen = optiTrack_client.rigid_bodies["Pen"]

            pen_markers = pen.markers

            pen_normal = calculate_normal(
                np.array(
                    [
                        pen_markers[0].position.x,
                        pen_markers[0].position.y,
                        pen_markers[0].position.z,
                    ]
                ),
                np.array(
                    [
                        pen_markers[1].position.x,
                        pen_markers[1].position.y,
                        pen_markers[1].position.z,
                    ]
                ),
                np.array(
                    [
                        pen_markers[2].position.x,
                        pen_markers[2].position.y,
                        pen_markers[2].position.z,
                    ]
                ),
            )

            pen_position = [pen.position.x, pen.position.y, pen.position.z]
            pen_tip_position = pen_position - pen_normal * 0.178  # pen length    f

            corners["corner" + str(count)] = pen_tip_position
            print("Mark Corner at : {}".format(corners["corner" + str(count)]))
            count += 1
    elif "char" in dir(key):  # check if char method exists,
        if key.char == "d":
            count -= 1
        elif key.char == "f":
            if count >= 4:
                width1 = np.linalg.norm(corners["corner1"] - corners["corner0"])
                width2 = np.linalg.norm(corners["corner3"] - corners["corner2"])
                height1 = np.linalg.norm(corners["corner2"] - corners["corner0"])
                height2 = np.linalg.norm(corners["corner3"] - corners["corner1"])

                top_left_2_top_right = (
                    corners["corner1"] - corners["corner0"]
                ) / width1
                bottom_left_2_bottom_right = (
                    corners["corner3"] - corners["corner2"]
                ) / width2
                top_left_2_bottom_left = (
                    corners["corner2"] - corners["corner0"]
                ) / height1
                top_right_2_bottom_right = (
                    corners["corner3"] - corners["corner1"]
                ) / height2

                calibrate_plane_dims = {
                    "width1": width1,
                    "width2": width2,
                    "height1": height1,
                    "height2": height2,
                }

                calibrate_plane_dirs = {
                    "top_left_2_top_right": top_left_2_top_right,
                    "bottom_left_2_bottom_right": bottom_left_2_bottom_right,
                    "top_left_2_bottom_left": top_left_2_bottom_left,
                    "top_right_2_bottom_right": top_right_2_bottom_right,
                }

                print("print marked dimensions and direction vectors")
                print(calibrate_plane_dims)
                print(calibrate_plane_dirs)
                print("---------------------------------------------")

                is_plane_created = True

            else:
                print("No enough corners")
        elif key.char == "r":
            is_plane_created = False
            count = 1


if __name__ == "__main__":
    # print("Before detect_touch_task")
    parser = argparse.ArgumentParser(description="Create a flask socketio server.")
    parser.add_argument(
        "--host_serve",
        action="store_true",
    )
    args = parser.parse_args()

    # background_thread = threading.Thread(
    #     target=tracking_markers,
    #     args=(
    #         is_connected,
    #         is_plane_created,
    #         is_calibrated,
    #         optiTrack_client,
    #         corners,
    #         calibrate_plane_dims,
    #         calibrate_plane_dirs,
    #     ),
    # )
    # background_thread.daemon = True
    # background_thread.start()

    # Start listening to keyboard events asynchronously
    keyboard_listener = keyboard.Listener(on_press=on_press)
    keyboard_listener.start()

    if args.host_serve:
        socketio.run(app, host="192.168.0.244", debug=True)
    else:
        # print("After detect_touch_task")
        socketio.run(app, debug=True)
