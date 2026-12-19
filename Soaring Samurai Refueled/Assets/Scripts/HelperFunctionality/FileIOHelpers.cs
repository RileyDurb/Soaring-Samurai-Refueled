using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class FileIOHelpers
{
    public static T[] LoadFromJson<T>(string json)
    {
        ArraySerializeWrapper<T> wrapper = JsonUtility.FromJson<ArraySerializeWrapper<T>>(json);
        return wrapper.mItems;
    }

    public static string ToJson<T>(T[] array, bool prettyPrint = false)
    {
        ArraySerializeWrapper<T> wrapper = new ArraySerializeWrapper<T>();
        wrapper.mItems = array;
        return JsonUtility.ToJson(wrapper, prettyPrint);
    }

    [System.Serializable]
    public class ArraySerializeWrapper<T>
    {
        public T[] mItems;
    }

    // Returns the persistent data path if in a build for proper writing, or the project directory if in the editor for easier access of saved data
    public static string GetEnvironmentRelevantSaveFilePath()
    {
        string saveFilepath = "";
#if UNITY_EDITOR
        saveFilepath = "";
#else
        saveFilepath = Application.persistentDataPath + "/";
#endif
        return saveFilepath;
    }

}