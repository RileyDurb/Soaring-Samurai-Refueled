using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CharacterDataManager : MonoBehaviour
{
    public enum Characters
    {
        BluePlayer,
        RedPlayer,
        YellowPlayer,
        GreenPlayer
    }

    [SerializeField] CharacterVisuals mCharacterVisualData;


    public CharacterVisuals GetCharacterVisualData()
    {
        return mCharacterVisualData;
    }

    public CharacterVisuals.CharacterVisualData GetCharactersData(Characters character)
    {
        return mCharacterVisualData.GetCharacterVisuals(character);
    }

    public int GetIndexOfCharacter(Characters characterToFindFor)
    {
        Array characters = Enum.GetValues(typeof(Characters));
        int indexOfDesiredColor = -1;
        int i = 0;
        foreach (Characters item in characters)
        {
            if (item == characterToFindFor)
            {
                indexOfDesiredColor = i;
                break;
            }
            i++;
        }

        return indexOfDesiredColor;
    }

    public Characters GetCharacterByIndex(int index)
    {
        return (Characters)Enum.GetValues(typeof(Characters)).GetValue(index);
    }
}
