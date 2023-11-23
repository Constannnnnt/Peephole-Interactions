import numpy as np
import cv2

# Set the dimensions of the image (adjust as needed)
image_width = 512
image_height = 512

# Create an empty grayscale image (all black)
image = np.zeros((image_height, image_width), dtype=np.uint8)

# Define the pyramid shape (you can adjust the parameters)
pyramid_height = 200
pyramid_base_width = 300

# Calculate the step size for each row
step_size = pyramid_base_width // (2 * pyramid_height)

# Draw the pyramid rows
for i in range(pyramid_height):
    row_width = pyramid_base_width - 2 * i * step_size
    start_col = (image_width - row_width) // 2
    end_col = start_col + row_width
    image[i, start_col:end_col] = 255  # Set pixel intensity to white

# Save the image
cv2.imwrite("pyramid.png", image)

print("Pyramid image saved as 'pyramid.png'")