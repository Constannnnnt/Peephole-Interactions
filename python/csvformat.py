import csv
import os

import pandas as pd

participant_folder = os.path.join(os.getcwd() + "/data/participant_{}".format(2))
print(participant_folder)

logs = os.listdir(participant_folder)
# self.parsedResultPath = participant_folder + "/"
# self.taskFile = None

# fi = []

output_file = "output.csv"
df = None
# if self.pathtodir is None:
for log in logs:
    if log.endswith("csv") and log.startswith("study"):
        # df = pd.read_csv(
        #     participant_folder + "/" + log, sep="\t", index_col=None, header=None
        # )[0]
        with open(
            participant_folder + "/" + log, "r", newline="", encoding="utf-8"
        ) as infile, open(output_file, "w", newline="", encoding="utf-8") as outfile:
            reader = csv.reader(infile, quotechar='"', quoting=csv.QUOTE_MINIMAL)
            writer = csv.writer(outfile, quotechar='"', quoting=csv.QUOTE_MINIMAL)

            for row in reader:
                cleaned_row = [
                    cell.replace('""', '"').strip() if cell else cell for cell in row
                ]
                writer.writerow(cleaned_row)

#     self.logs = pd.concat(fi, axis=0, ignore_index=True)
# df.to_csv("output.csv", index=False, quoting=csv.QUOTE_NONE, escapechar=" ")
