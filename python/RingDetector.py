import copy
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
from pyqtgraph.Qt import QtCore, QtGui, QtWidgets
from scipy.ndimage import gaussian_filter1d
from scipy.signal import correlate, find_peaks, savgol_filter
from scipy.stats import norm


def smoothing_factor(t_e, cutoff):
    r = 2 * math.pi * cutoff * t_e
    return r / (r + 1)


def exponential_smoothing(a, x, x_prev):
    return a * x + (1 - a) * x_prev


class OneEuroFilter:
    def __init__(self, t0, x0, dx0=0.0, min_cutoff=1.0, beta=0.0,
                 d_cutoff=1.0):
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


class MinMaxScaler:
    def __init__(self):
        self.window_min = 0
        self.window_max = 0

    def update_min_max(self, d: float):
        self.window_max = max(self.window_max, d)
        self.window_min = min(self.window_min, d)

    def min_max_scale(self, d):
        if (self.window_max == self.window_min):
            return d
        else:
            return (d - self.window_min) / (self.window_max - self.window_min)
            
    def print(self):
        print ("max: {}, min: {}".format(self.window_max, self.window_min))

class MeanStdScaler:
    def __init__(self):
        self.n = 0
        self.mean = 0
        self.variance = 0
    
    def update_mean_var(self, new_data):
        self.n += 1
        delta = new_data - self.mean
        self.mean += delta / self.n
        delta2 = new_data - self.mean
        self.variance += delta * delta2
    
    def normalize(self, new_data):
        normlized_point = new_data
        if (self.n > 1):
            std_dev = np.sqrt(self.variance / (self.n - 1))
            normlized_point = (new_data - self.mean) / std_dev
        
        return normlized_point
            
class RobustScaler:
    def __init__(self):
        self.center = None
        self.scale = None

    def fit(self, x):
        if (len(x) == 0):
            return self
        
        # If this is the first fit, initialize the center and scale
        self.center = np.median(x)
        q1 = np.percentile(x, 25)
        q3 = np.percentile(x, 75)
        self.scale = q3 - q1
        
        return self

    def transform(self, x):
        if (self.scale is None or self.scale == 0.0):
            return x
        else:
            return (x - self.center) / self.scale

    def fit_transform(self, x):
        self.fit(x)
        return self.transform(x)
    

vendor_id = 0x2341  # Replace with your actual vendor ID
product_id = 0x8054  # Replace with your actual product ID

# Set up the application and graphics window
app = QtWidgets.QApplication([])
win = pg.GraphicsLayoutWidget(show=True, title="Real-Time Plot")
plot = win.addPlot(title="Time-Series Data")
plot.setYRange(0, 300)
# plot.getAxis('left').setRange(0, 1)
# plot.getAxis('left').setTicks([(i, f"{i:.2f}") for i in range(0, 11, 1)])
curve1 = plot.plot(pen='y')
curve2 = plot.plot(pen="g")
curve3 = plot.plot(pen="b")
curve4 = plot.plot(pen="r")
curve5 = plot.plot(pen="purple")

# The filtered signal
min_cutoff = 0.006
beta = 0.001
one_euro_filter = OneEuroFilter(
    0, 0,
    min_cutoff=min_cutoff,
    beta=beta
)

# Initialize empty data arrays
time_data = []
value_data = queue.Queue(maxsize=300)
filter_value_data = queue.Queue(maxsize=300)

peak_counter = 0
# Find and open the HID device
device = hid.device()
device.open(vendor_id, product_id)
device.set_nonblocking(1)

normlizer = MinMaxScaler()
robustscaler = RobustScaler()
amplitude = set()

test_peak = 0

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

def thresholding_algo(y, lag, threshold, influence):
    """ Z-Scores peak Detection: works well after normalization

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
    avgFilter = [0]*len(y)
    stdFilter = [0]*len(y)
    avgFilter[lag - 1] = np.mean(y[0:lag])
    stdFilter[lag - 1] = np.std(y[0:lag], ddof=1)
    for i in range(lag, len(y)):
        if abs(y[i] - avgFilter[i-1]) > threshold * stdFilter [i-1]:
            if y[i] > avgFilter[i-1]:
                signals[i] = 1
            else:
                signals[i] = -1

            filteredY[i] = influence * y[i] + (1 - influence) * filteredY[i-1]
            avgFilter[i] = np.mean(filteredY[(i+1-lag):(i+1)])
            stdFilter[i] = np.std(filteredY[(i+1-lag):(i+1)], ddof=1)
        else:
            signals[i] = 0
            filteredY[i] = y[i]
            avgFilter[i] = np.mean(filteredY[(i+1-lag):(i+1)])
            stdFilter[i] = np.std(filteredY[(i+1-lag):(i+1)], ddof=1)

    return dict(signals = np.asarray(signals),
                avgFilter = np.asarray(avgFilter),
                stdFilter = np.asarray(stdFilter))

def merge_array(arr, threshold=10):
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

# Function to update the plot with new data
def update_plot():
    global time_data, value_data, filter_value_data
    global detector
    global peak_counter
    global normlizer
    global robustscaler
    global test_peak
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
    dataRaw = device.read(2)  # Adjust the buffer size as needed
    threshold = 2
    threshold_window_size = 10
    
    lag = 30
    threshold = 3
    influence = 0
    amplitude_threshold = 0.1
    
    data = (dataRaw[0] << 8) + dataRaw[1]
    
    if data:
        # Process the received data
        data -= 11
        
        if (len(time_data) < 300):
            time_data.append(len(time_data))
        # value_data.put(data[0])  # Assuming the first byte of data is the value
        
        value_list = list(value_data.queue)
        
        
        # if (len(time_data) < 50):
        #     normlizer.update_min_max(d)
        #     filter_value_data.put(d)
        # else:
        #     normlizer.update_min_max(d)
        #     norm_d = normlizer.min_max_scale(d)
        #     filter_value_data.put(norm_d)
        # normlizer.update_mean_var(d)
        # norm_d = normlizer.normalize(d)
        # filter_value_list = list(filter_value_data.queue)
        
        # double gaussain filter to stablize the value 
        # y3 = gaussian_filter1d(value_list, 3)
        # y3 = gaussian_filter1d(y3, 6)
        # y3 = list(map(lambda x: math.log(x + 1), y3))
        # y6 = gaussian_filter1d(filter_value_list, 5)
        
        scaler = robustscaler.fit(value_list)
        d = scaler.transform(data)
        
        norm_d = normlizer.min_max_scale(d)
        value_data.put(data)
        normlizer.update_min_max(d)
        
        d = one_euro_filter(time.time() * 1000, data)
        
        filter_value_data.put(d)
    

        filter_value_list = list(filter_value_data.queue)
        value_list = list(value_data.queue)

        y6 = gaussian_filter1d(filter_value_list, 5)
        # true_peaks = np.where(np.abs(filter_value_list) > threshold)[0]
        # if (len(true_peaks) > threshold_window_size):
        #     detected_peaks = detector.detect(true_peaks, [time.time()])
        #     if (len(detected_peaks) > 0):
        #         print("peaks {}".format(peak_counter + 1))
        #         peak_counter += 1

        #     with value_data.mutex:
        #         value_data.queue.clear()
        #         time_data.clear()
            
        #     with filter_value_data.mutex:
        #         filter_value_data.queue.clear()
        if (len(filter_value_list) > lag):
            result = thresholding_algo(filter_value_list, lag=lag, threshold=threshold, influence=influence)
            # these will produce the indexes for the peaks            
            
            # a real peak will have a start and end index: filter out all candidate peaks
            # print("---------------original---------")
            # print(true_peaks)
            
            # n_true_peaks = len(true_peaks)
            # removal_idx = []
            
            # if (n_true_peaks == 1):
            #     true_peaks = np.array([])
            # else:
            #     # filter out non-pair peaks
            #     i = 0
            #     while (i < n_true_peaks):
            #         pi = true_peaks[i]
            #         pj = true_peaks[i + 1]
                    
            #         if (pj - pi != 1):
            #             removal_idx.append(i)
            #             i += 1
            #         else:
            #             i += 2
                    
            #         if (i >= n_true_peaks or i + 1 >= n_true_peaks):
            #             break

            
            # ## we get the indexes, now we use the amplitude for further filtering
            # clean_true_peaks = np.delete(true_peaks, removal_idx) 
            
            
            peaks = np.concatenate(np.where(np.array(filter_value_list) > 50)).tolist()

            merged_peaks = merge_array(peaks)

            if len(merged_peaks) != 0:
                print(merged_peaks)
            
            # print(merged_peaks)
            
            # if (test_peak != len(merged_peaks)):
            #     print(len(merged_peaks))
            #     test_peak = len(merged_peaks)
            
            # remove non-positive signal
            # non_pos_signals_idx = [i for i, peak in enumerate(merged_peaks) if filter_value_list[peak] <= 0 or result["signals"][peak] <= 0]
            # non_pos_signals = [merged_peaks[i] for i in non_pos_signals_idx]
            
            # these are just for visualizations
            # removed_signals = copy.deepcopy(result["signals"])
            # for signal in non_pos_signals:
            #    removed_signals[signal - 1:signal + 1] = 0

            # merged_peaks = np.delete(merged_peaks, non_pos_signals_idx)
            
            # print(merged_peaks)
            
            # I will not handle pesudo peaks here
            
            # 
                
            
            
            # for i in range(0, len(merged_peaks)):
            #     # print("peak value: {}".format(filter_value_list[clean_true_peaks[i]]))
            #     a = filter_value_list[merged_peaks[i]]
            #     a_prev = np.mean(filter_value_list[merged_peaks[i]-lag:merged_peaks[i]])
            #     if (abs(a - a_prev) > amplitude_threshold):
            #         if (abs(a - a_prev) not in amplitude):
            #             amplitude.add(abs(a - a_prev))
            #         # filter_value_list[merged_peaks[i]] = amplitude_threshold
            #             print("peaks {}".format(peak_counter + 1))
            #             peak_counter += 1
            
            # # so now, remove all peaks now, 
            # if (len(merged_peaks) == 0):
            #     amplitude.clear()
            # else:
            #     tmp = set()
            #     for a in amplitude:
            #         check = False
            #         for i in range(0, len(merged_peaks)):
            #             # print("peak value: {}".format(filter_value_list[clean_true_peaks[i]]))
            #             atmp = filter_value_list[merged_peaks[i]]
            #             atmp_prev = np.mean(filter_value_list[merged_peaks[i]-lag:merged_peaks[i]])
            #             diff_tmp = abs(atmp_prev - atmp)
            #             if (abs(a - diff_tmp) < 1e-9):
            #                 check = True
            #                 break
            #         if (not check):
            #             tmp.add(a)
                
            #     for a in tmp:
            #         amplitude.remove(a)
            # curve4.setData(time_data, result["signals"])
            curve4.setData(time_data, filter_value_list)

            # curve2.setData(time_data, removed_signals)

        # mv = moving_average(y3, 50)
        # emv = exponential_moving_average(y3, 5)
        # d1 = denoise_wavelet_threshold(y3)
        
        # p_localmax = find_local_maxima(y3)
        # p_cwt = find_peaks_cwt(y6)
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
        # curve1.setData(time_data, value_list)
        # curve1.setData(time_data, mv)
        # curve1.setData(time_data, emv)
        # curve2.setData(time_data, y6)
        # curve2.setData(time_data, list(filter_value_data.queue))
        # curve4.setData(time_data, mv)
        # curve5.setData(time_data, d1)
        
        if (value_data.full()):
            value_data.get()
            
        if (filter_value_data.full()):
            filter_value_data.get()

# Set up a timer to call the update_plot function at a specified interval
timer = QtCore.QTimer()
timer.timeout.connect(update_plot)
timer.start(5)  # Adjust the timer interval as needed (in milliseconds)

# Start the application event loop
if __name__ == '__main__':
    QtWidgets.QApplication.instance().exec_()

# Close the HID device when the application is closed
device.close()
