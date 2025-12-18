import argparse
import threading
import time

import eventlet
import natnetclient as natnet
import numpy as np

optiTrack_client = natnet.NatClient(
    client_ip="127.0.0.1", data_port=1511, comm_port=1510
)


while True:
    print(optiTrack_client.rigid_bodies["Pen"].position)
