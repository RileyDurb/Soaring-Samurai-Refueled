using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEngine;

public class TextInputDropdown : MonoBehaviour
{
    [SerializeField] TMP_Dropdown Dropdown;
    [SerializeField] TMP_InputField TextInputField;

    public Action<int, string> RecieveDropdownSelection;

    // Start is called before the first frame update
    void Start()
    {
        Dropdown.onValueChanged.AddListener(HandleDropdownSelection);
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public void InitializeWithOptions(List<string> options, int defaultOptionToPickIndex = -1)
    {
        // Clear any existing option
        Dropdown.ClearOptions();


        List<TMP_Dropdown.OptionData> dropdownOptions = new List<TMP_Dropdown.OptionData>(); // Clear old options


        // Make all existing filenames dropdown options
        foreach (string optionName in options)
        {
            TMP_Dropdown.OptionData option = new TMP_Dropdown.OptionData();
            option.text = optionName;

            dropdownOptions.Add(option);
        }

        Dropdown.AddOptions(dropdownOptions);

        if (defaultOptionToPickIndex >= 0)
        {
            Dropdown.SetValueWithoutNotify(defaultOptionToPickIndex); // Set default option in dropdown
            TextInputField.text = Dropdown.options[defaultOptionToPickIndex].text; // Give the input field the selected text
        }
    }

    public void HandleDropdownSelection(int selectedIndex)
    {
        TextInputField.text = Dropdown.options[selectedIndex].text;

        RecieveDropdownSelection?.Invoke(selectedIndex, Dropdown.options[selectedIndex].text);
    }
}
