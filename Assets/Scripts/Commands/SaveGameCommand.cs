using Enums;
using Keys;
using System.Collections.Generic;

namespace Commands
{
    public class SaveGameCommand
    {
        public void OnSaveData(SaveLoadStates states, int newValue, string fileName = "SaveFile")
        {
            ES3.Save(states.ToString(), newValue, fileName + ".es3");
        }
        public void OnSaveList(SaveLoadStates states, List<int> newList, string fileName = "SaveFile")
        {
            ES3.Save(states.ToString(), newList, fileName + ".es3");
        }
        public void OnSaveLong(SaveLoadStates states, long newValue, string fileName = "SaveFile")
        {
            ES3.Save(states.ToString(), newValue, fileName + ".es3");
        }
        public void OnSaveFloat(SaveLoadStates states, float newValue, string fileName = "SaveFile")
        {
            ES3.Save(states.ToString(), newValue, fileName + ".es3");
        }
        public void OnSaveString(SaveLoadStates states, string newValue, string fileName = "SaveFile")
        {
            ES3.Save(states.ToString(), newValue, fileName + ".es3");
        }

        public void SaveLevelRewardBoost(int levelId, int money, string fileName)
        {
            using var writer = ES3Writer.Create(new ES3Settings(fileName + ".es3"));
            writer.Write<int>(SaveLoadStates.LastRewardedClearLevel.ToString(), levelId);
            writer.Write<int>(SaveLoadStates.Money.ToString(), money);
            writer.Save();
        }
    }
}
