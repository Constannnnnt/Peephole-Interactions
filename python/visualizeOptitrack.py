import sys

import natnetclient as natnet
import numpy as np
import pyqtgraph as pg
import pyqtgraph.opengl as gl
from pyqtgraph.Qt import QtCore, QtGui, QtWidgets
from scipy.spatial.transform import Rotation as R


def euler_to_rotation_matrix(angles):
    phi, theta, psi = angles  # Euler angles: roll, pitch, yaw
    R_roll = np.array(
        [[1, 0, 0], [0, np.cos(phi), -np.sin(phi)], [0, np.sin(phi), np.cos(phi)]]
    )
    R_pitch = np.array(
        [
            [np.cos(theta), 0, np.sin(theta)],
            [0, 1, 0],
            [-np.sin(theta), 0, np.cos(theta)],
        ]
    )
    R_yaw = np.array(
        [[np.cos(psi), -np.sin(psi), 0], [np.sin(psi), np.cos(psi), 0], [0, 0, 1]]
    )
    return R_roll.dot(R_pitch).dot(R_yaw)


def calculate_normal(v1, v2, v3):
    # Calculate vectors representing two edges of the triangle
    edge1 = v2 - v1
    edge2 = v3 - v1

    # Calculate the cross product of the edges
    normal = np.cross(edge1, edge2)

    # Normalize the resulting vector to get the unit normal
    normal /= np.linalg.norm(normal)

    return normal


class RealTimePlot3D(QtWidgets.QWidget):
    def __init__(self):
        super().__init__()

        self.view = gl.GLViewWidget()
        self.view.setBackgroundColor((0, 0, 0, 0))

        self.layout = QtWidgets.QVBoxLayout()
        self.layout.addWidget(self.view)
        self.setLayout(self.layout)

        self.scatter = gl.GLScatterPlotItem(pos=np.zeros((1, 3)), size=20)
        self.view.addItem(self.scatter)

        # Add axes
        ax = gl.GLAxisItem()
        ax.setSize(20, 20, 20)
        self.view.addItem(ax)

        self.optiTrack_client = natnet.NatClient(
            client_ip="127.0.0.1", data_port=1511, comm_port=1510
        )

        # self.data = self.optiTrack_client.rigid_bodies["Pen"].position

        self.timer = QtCore.QTimer()
        self.timer.timeout.connect(self.update_plot)
        self.timer.start(10)  # Update every 10 milliseconds (adjust as needed)

    def update_plot(self):
        new_data = self.optiTrack_client.rigid_bodies["Pen"].position

        markers = self.optiTrack_client.rigid_bodies["Pen"].markers

        normal = calculate_normal(
            np.array(
                [markers[0].position.x, markers[0].position.y, markers[0].position.z]
            ),
            np.array(
                [markers[1].position.x, markers[1].position.y, markers[1].position.z]
            ),
            np.array(
                [markers[2].position.x, markers[2].position.y, markers[2].position.z]
            ),
        )

        quat = [
            self.optiTrack_client.rigid_bodies["Pen"].quaternion.x,
            self.optiTrack_client.rigid_bodies["Pen"].quaternion.y,
            self.optiTrack_client.rigid_bodies["Pen"].quaternion.z,
            self.optiTrack_client.rigid_bodies["Pen"].quaternion.w,
        ]

        rotation_matrix = R.from_quat(quat).as_matrix()

        self.data = [new_data.x, new_data.y, new_data.z]
        tip_data = self.data - rotation_matrix[:, 1] * 0.1836
        self.scatter.setData(pos=np.array([self.data, tip_data]))


if __name__ == "__main__":
    app = QtWidgets.QApplication(sys.argv)
    window = RealTimePlot3D()
    window.show()
    window.resize(1280, 960)  # Set the window size to 500x500
    sys.exit(app.exec_())
