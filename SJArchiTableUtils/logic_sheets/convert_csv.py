import csv
import pathlib
import pickle
import re

def main():
    folder = pathlib.Path(__file__).parent.resolve()
    csv_path = folder / 'SJArchipelago_Tables - Logic Sheet.csv'
    with open(csv_path) as file:
        reader = csv.DictReader(file)
        location_logic = [i for i in reader if i["Location Name"]]

    print(location_logic)

    required_items_dict = location_logic.copy()
    location_logic_dict = {}
    for location in required_items_dict:
        name = location.pop("Location Name")
        item_list = [i for i in location.values() if i]
        
        new_item_list = []
        for item in item_list:
            
            split_caps = re.findall("[A-Z][^A-Z]*", item)
            if len(split_caps) > 0:
                new_name = " ".join(split_caps)
            new_item_list.append(new_name)
        location_logic_dict[name] = new_item_list

    
    pickle_path = folder / 'SJArchipelago_Tables - LocationLogic.pickle'

    with open(pickle_path, 'wb') as file:
        pickle.dump(location_logic_dict, file)


if __name__ == '__main__':
    main()