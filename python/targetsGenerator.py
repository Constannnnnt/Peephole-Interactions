import json
import math
import os
import random
from collections import OrderedDict, defaultdict

import numpy as np


def removeExistingFile(filename: str):
    currentPath = os.getcwd()
    filePath = os.path.join(os.getcwd(), filename)

    try:
        if os.path.exists(filePath):
            os.remove(filePath)
    except:
        print("file deteled error")


def saveTargets(data: dict, filename: str):
    currentPath = os.getcwd()
    filePath = os.path.join(os.getcwd(), filename)
    with open(filePath, "w") as json_file:
        json.dump(data, json_file, indent=4)


def generateRandomStartPosition(region: int, amplitude: float, size: float) -> np.array:
    center = np.array([0.0, 0.0])
    if region == 0:
        center = np.array([-amplitude / 2, 0.0])
    else:
        center = np.array([amplitude / 2, 0.0])

    half_size = size / 2
    # random_position = center + np.random.uniform(
    #     low=-half_size, high=half_size, size=(2,)
    # )
    angle = np.random.uniform(0, 2 * np.pi)
    radius = np.random.uniform(0, size / 2)

    random_position = center + np.array(
        [radius * np.cos(angle), radius * np.sin(angle)]
    )
    return random_position


def isNoColliding(positions: np.array, position: np.array, width) -> bool:
    notCollidingEveryPosition = True
    for p in positions:
        if np.linalg.norm(p - position) < width / 2:
            notCollidingEveryPosition = False

    return notCollidingEveryPosition


def generateNewRandomPosition(
    positions: np.array,
    position: np.array,
    region: int,
    amplitude: float,
    size: float,
    width: float,
) -> np.array:
    loop = 0
    while True:
        loop += 1
        next_region = 1 if region == 0 else 0

        random_position = generateRandomStartPosition(next_region, amplitude, size)
        distance = np.linalg.norm(random_position - position)
        if np.isclose(distance, amplitude) and isNoColliding(
            positions, random_position, width / 100.0
        ):
            return random_position

        # Just tried many times, don't matter here
        if loop > 10000000:
            break

    return np.array([0.0, 0.0])


def main():
    JsonFile = "targetsData.json"

    removeExistingFile(JsonFile)

    Targets = {}
    Targets["Block"] = []

    AMPLITUDEs = [0.32, 0.48, 0.64]
    WIDTHs = [2, 4]
    SIZEs = [12]
    NUMTRIALs = 5
    BLOCKs = 5
    AREASize = 0.3

    IDs = defaultdict(list)
    for amplitude in AMPLITUDEs:
        for width in WIDTHs:
            key = math.log(((amplitude * 100) / width + 1), 2)
            IDs[key].append((amplitude, width))

    Sorted_IDs = OrderedDict(sorted(IDs.items()))

    for i in range(BLOCKs):
        for k, v in Sorted_IDs.items():
            for t in v:
                amplitude = t[0]
                width = t[1]

                block_info = {}
                block_info["Index"] = i
                block_info["ID"] = k
                block_info["BlockInfo"] = {}

                block_info["BlockInfo"]["Width"] = width
                block_info["BlockInfo"]["Amplitude"] = amplitude
                block_info["BlockInfo"]["Positions"] = []

                positions = np.array([[0.0, 0.0]])
                last_region = random.choice([0, 1])
                # generate the initial position
                last_position = generateRandomStartPosition(
                    last_region, amplitude, AREASize
                )

                for n in range(NUMTRIALs):
                    new_position = generateNewRandomPosition(
                        positions,
                        last_position,
                        last_region,
                        amplitude,
                        AREASize,
                        width,
                    )

                    distance = np.linalg.norm(new_position - np.array([0.0, 0.0]))

                    if np.isclose(distance, 0):
                        print("No solution found for {} & {}".format(width, amplitude))
                    else:
                        last_position = new_position
                        last_region = 1 if last_region == 0 else 0
                        positions = np.append(positions, [new_position], axis=0)

                positions = np.delete(
                    positions, 0, axis=0
                ).tolist()  # remove the first one

                block_info["BlockInfo"]["Positions"] = positions

                Targets["Block"].append(block_info)
            # save these positions in a json

    saveTargets(Targets, JsonFile)


if __name__ == "__main__":
    main()
