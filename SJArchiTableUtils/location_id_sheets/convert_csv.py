import csv
import json
import pathlib
import pickle

def main():
    current_path = pathlib.Path(__file__).parent.resolve()
    csv_file = current_path / "SJArchipelago_Tables - Locations Sheet.csv"
    with open(csv_file) as file:
        reader = csv.DictReader(file)
        data = [i for i in reader]
    for i in data:
        i["APWorld Location ID"] = int(i["APWorld Location ID"])
        i["Berry"] = bool(i["Berry"])
        i["Clear"] = bool(i["Clear"])
        i["Silver"] = int(i["Silver"]) if i["Silver"] else 0
        i["Golden"] = int(i["Golden"]) if i["Golden"] else 0
        i["Cat"] = int(i["Cat"]) if i["Cat"] else 0
        i["Gym"] = bool(i["Gym"])
    
    sid_to_dict = {i["Location ID"]: i for i in data}
    hrn_to_dict = {i["Human Readable Name"]: i for i in data}

    SID_to_dictjson = current_path / "SJArchipelago_Tables - LocationIDs.json"
    HRN_to_dictpickle = current_path / "SJArchipelago_Tables - LocationIDs.pickle"

    # to the client
    with open(SID_to_dictjson, 'w') as file:
        json.dump(sid_to_dict, file, indent=3)
    
    # to the apworld
    with open(HRN_to_dictpickle, 'wb') as file:
        pickle.dump(hrn_to_dict, file)
    
if __name__ == '__main__':
    main()