import pathlib
import pickle

path = pathlib.Path(__file__).parent.resolve() / "SJArchipelago_Tables - LocationLogic.pickle"
with open(path, "rb") as file:
    data = pickle.load(file)
[print(i, j) for i, j in data.items()]