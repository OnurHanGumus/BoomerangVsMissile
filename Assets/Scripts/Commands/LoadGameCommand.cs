using Enums;
using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;

namespace Commands
{
    public class LoadGameCommand
    {
        public int OnLoadGameData(SaveLoadStates saveLoadStates, string fileName = "SaveFile")
        {
            if (fileName.Equals(SaveFiles.GameOptions.ToString()))
            {
                return ES3.Load<int>(saveLoadStates.ToString(), fileName + ".es3", 1);
            }
            if (saveLoadStates == SaveLoadStates.Money && !ES3.KeyExists(saveLoadStates.ToString(), fileName + ".es3"))
            {
                if (ES3.KeyExists("Gem", fileName + ".es3"))
                {
                    return ES3.Load<int>("Gem", fileName + ".es3", 0);
                }
            }
            //else if (!ES3.FileExists(fileName + ".es3")) { return 0; }
            return ES3.Load<int>(saveLoadStates.ToString(), fileName + ".es3", 0);
        }
        public List<int> OnLoadGameList(SaveLoadStates saveLoadStates, string fileName = "SaveFile")
        {
            //if (!ES3.FileExists(fileName + ".es3")) { return new List<int>() { 1, 0, 0, 0 }; }
            return ES3.Load<List<int>>(saveLoadStates.ToString(), fileName + ".es3", new List<int>() { 1, 0, 0, 0 });
        }
        public int OnLoadGameDataWithDefault(SaveLoadStates saveLoadStates, int defaultValue, string fileName = "SaveFile")
        {
            return ES3.Load<int>(saveLoadStates.ToString(), fileName + ".es3", defaultValue);
        }
        public long OnLoadLong(SaveLoadStates saveLoadStates, long defaultValue = 0L, string fileName = "SaveFile")
        {
            return ES3.Load<long>(saveLoadStates.ToString(), fileName + ".es3", defaultValue);
        }
        public float OnLoadFloat(SaveLoadStates saveLoadStates, float defaultValue = 0f, string fileName = "SaveFile")
        {
            return ES3.Load<float>(saveLoadStates.ToString(), fileName + ".es3", defaultValue);
        }
        public string OnLoadString(SaveLoadStates saveLoadStates, string defaultValue = "", string fileName = "SaveFile")
        {
            return ES3.Load<string>(saveLoadStates.ToString(), fileName + ".es3", defaultValue);
        }
        public bool HasKey(SaveLoadStates saveLoadStates, string fileName = "SaveFile")
        {
            return ES3.KeyExists(saveLoadStates.ToString(), fileName + ".es3");
        }
    }
}
