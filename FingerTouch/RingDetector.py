import math
import queue
import statistics
import time
from datetime import datetime
from functools import reduce

import hid
import matplotlib.pyplot as plt
import numpy as np
import pyqtgraph as pg
import pywt
from PyEMD import EMD
from pyqtgraph.Qt import QtCore, QtGui, QtWidgets
from scipy.ndimage import gaussian_filter1d
from scipy.signal import correlate, find_peaks, savgol_filter
from scipy.stats import norm

vendor_id = 0x2341  # Replace with your actual vendor ID
product_id = 0x8054  # Replace with your actual product ID

# Set up the application and graphics window
app = QtWidgets.QApplication([])
win = pg.GraphicsLayoutWidget(show=True, title="Real-Time Plot")
plot = win.addPlot(title="Time-Series Data")
curve1 = plot.plot(pen='y')
curve2 = plot.plot(pen="g")
curve3 = plot.plot(pen="b")
curve4 = plot.plot(pen="r")
curve5 = plot.plot(pen="purple")

# Initialize empty data arrays
time_data = []
value_data = queue.Queue(maxsize=300)

peak_counter = 0
# Find and open the HID device
device = hid.device()
device.open(vendor_id, product_id)
device.set_nonblocking(1)

class PeakDetector:
    def __init__(self, min_timespan):
        self.min_timespan = min_timespan
        self.last_peak_time = None

    def detect(self, peaks, times):
        detected_peaks = []
        for peak, time in zip(peaks, times):
            if self.last_peak_time is None or (time - self.last_peak_time) * 1000 >= self.min_timespan:
                detected_peaks.append(peak)
                self.last_peak_time = time
            
        return detected_peaks

detector = PeakDetector(min_timespan=300.0)  # Change 1.0 to your desired time-span

def detect_peaks_fft(signal, threshold=0.9):
    fft_result = np.fft.fft(signal)
    freqs = np.fft.fftfreq(len(signal))
    amplitudes = np.abs(fft_result)
    
    # Identify peaks above the threshold
    peak_indices = np.where(amplitudes > threshold)[0]
    peak_frequencies = freqs[peak_indices]
    
    return peak_frequencies, peak_indices

def find_local_maxima(signal, window_size=5):
    # Find local maxima using a sliding window
    peaks = []
    for i in range(len(signal)):
        left = max(0, i - window_size // 2)
        right = min(len(signal), i + window_size // 2 + 1)
        if signal[i] == np.max(signal[left:right]):
            peaks.append(i)
    return peaks

def find_peaks_cwt(signal, wavelet='morl', widths=np.arange(1, 10)):

    cwt_coeffs, _ = pywt.cwt(signal, widths, wavelet)
    peaks = []
    for i in range(len(signal)):
        if i > 0 and i < len(signal) - 1:
            if cwt_coeffs[0, i] > cwt_coeffs[0, i - 1] and cwt_coeffs[0, i] > cwt_coeffs[0, i + 1]:
                peaks.append(i)
    return peaks

def find_peaks_emd(signal):
    emd = EMD()
    imfs = emd(signal)
    peaks = []
    for imf in imfs:
        local_maxima = find_local_maxima(imf)
        peaks.extend(local_maxima)
    return peaks

def find_peaks_segments(signal, segment_size=10):
    num_segments = len(signal) // segment_size
    peaks = []
    for i in range(num_segments):
        segment = signal[i * segment_size: (i + 1) * segment_size]
        local_maxima = find_local_maxima(segment)
        peaks.extend(local_maxima)
    return peaks


def denoise_wavelet_threshold(signal, threshold_type='soft', wavelet='db4'):
    w= pywt.Wavelet(wavelet)
    max_level = pywt.dwt_max_level(data_len=len(signal), filter_len=w.dec_len)
    coeffs = pywt.wavedec(signal, wavelet, level=max_level)
    threshold = np.std(coeffs[-1]) * np.sqrt(2 * np.log(len(signal)))
    
    if threshold_type == 'soft':
        denoised_coeffs = [pywt.threshold(c, threshold, mode='soft') for c in coeffs]
    elif threshold_type == 'hard':
        denoised_coeffs = [pywt.threshold(c, threshold, mode='hard') for c in coeffs]
    else:
        raise ValueError("Invalid threshold type. Choose 'soft' or 'hard'.")
    
    denoised_signal = pywt.waverec(denoised_coeffs, wavelet)
    
    # Pad or truncate denoised signal to match original length
    if len(denoised_signal) < len(signal):
        denoised_signal = np.pad(denoised_signal, (0, len(signal) - len(denoised_signal)))
    elif len(denoised_signal) > len(signal):
        denoised_signal = denoised_signal[:len(signal)]
    
    return denoised_signal

def moving_average(data, window_size):
    """
    Calculate the moving average of a given list of data.

    Parameters:
    - data (list): Input data.
    - window_size (int): Size of the moving average window.

    Returns:
    - list: Moving averages.
    """
    cumsum = [0] * (len(data) + 1)
    for i in range(1, len(cumsum)):
        cumsum[i] = cumsum[i - 1] + data[i - 1]

    ma = [(cumsum[i] - cumsum[max(0, i - window_size)]) / min(i, window_size) for i in range(1, len(cumsum))]
    return ma

def exponential_moving_average(data, window_size, weighting_factor=0.1):
    ema = np.zeros(len(data))
    sma = np.mean(data[:window_size])
    ema[window_size - 1] = sma
    for i in range(window_size, len(data)):
        ema[i] = (data[i] * weighting_factor) + (ema[i - 1] * (1 - weighting_factor))
    return ema

# Function to update the plot with new data
def update_plot():
    global time_data, value_data
    global detector
    global peak_counter
    # # Define the parameters of the normal distribution
    # mu = 0    # mean
    # sigma = 1 # standard deviation

    # # Generate the x values
    # x = np.linspace(mu - 3*sigma, mu + 3*sigma, 30)

    # # Generate the y values according to the normal distribution
    # y = norm.pdf(x, mu, sigma)

    # # Now 'y' is your template signal
    # template = y
    # Read data from the HID device
    data = device.read(1)  # Adjust the buffer size as needed
    threshold = 1
    threshold_window_size = 3

    if data:
        # Process the received data
        data[0] -= 11
        if (len(time_data) < 300):
            time_data.append(len(time_data))
        value_data.put(data[0])  # Assuming the first byte of data is the value
        
        value_list = list(value_data.queue)
        
        # double gaussain filter to stablize the value 
        # y3 = gaussian_filter1d(value_list, 3)
        # y3 = gaussian_filter1d(y3, 6)
        # y3 = list(map(lambda x: math.log(x + 1), y3))
        y6 = gaussian_filter1d(value_list, 5)
        true_peaks = np.where(np.abs(y6) > threshold)[0]
        if (len(true_peaks) > threshold_window_size):
            detected_peaks = detector.detect(true_peaks, [time.time()])
            if (len(detected_peaks) > 0):
                print("peaks {}".format(peak_counter + 1))
                peak_counter += 1

            with value_data.mutex:
                value_data.queue.clear()
                time_data.clear()
            
        # mv = moving_average(y3, 50)
        # emv = exponential_moving_average(y3, 5)
        # d1 = denoise_wavelet_threshold(y3)
        
        # p_localmax = find_local_maxima(y3)
        p_cwt = find_peaks_cwt(y6)
        # p_emd = find_peaks_emd(y3)
        # p_segments = find_peaks_segments(y3)
        
        # print("localmax: ------------------------------")
        # print(p_localmax)
\
        # print("emd: ------------------------------")
        # print(p_emd)
        # print("segments: ------------------------------")
        # print(p_segments)
        
        # if len(time_data) == 300:
        #     print(reduce(lambda a, b: a + b, value_list) / len(value_list) )
        #     print(statistics.pstdev(value_list))
        #     time_data.clear()
            # value_data.clear()
            # y3.clear()
            # y6.clear()
           #  savgol_v.clear()
            # mv.clear()
            # emv.clear()
        # Keep a maximum of 100 data points for display
        # if len(time_data) > 100:
        #     # time_data.pop(0)
        #     value_data.pop(0)

        # Update the plot
        # curve1.setData(time_data, list(value_data.queue))
        # curve1.setData(time_data, mv)
        # curve1.setData(time_data, emv)
        curve2.setData(time_data, y6)
        # curve3.setData(time_data, savgol_v)
        # curve4.setData(time_data, mv)
        # curve5.setData(time_data, d1)
        
        if (value_data.full()):
            value_data.get()

# Set up a timer to call the update_plot function at a specified interval
timer = QtCore.QTimer()
timer.timeout.connect(update_plot)
timer.start(10)  # Adjust the timer interval as needed (in milliseconds)

# Start the application event loop
if __name__ == '__main__':
    QtWidgets.QApplication.instance().exec_()

# Close the HID device when the application is closed
device.close()
