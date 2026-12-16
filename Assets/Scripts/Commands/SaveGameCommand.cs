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

        public void SaveLevelClear(int unlockedLevelId, int money, int winsSinceRewardOffer, string fileName)
        {
            using var writer = ES3Writer.Create(new ES3Settings(fileName + ".es3"));
            writer.Write<int>(SaveLoadStates.Level.ToString(), unlockedLevelId);
            writer.Write<int>(SaveLoadStates.Money.ToString(), money);
            writer.Write<int>(SaveLoadStates.WinsSinceRewardOffer.ToString(), winsSinceRewardOffer);
            writer.Save();
        }

        public void SaveLevelRewardBoost(int levelId, int money, string fileName)
        {
            using var writer = ES3Writer.Create(new ES3Settings(fileName + ".es3"));
            writer.Write<int>(SaveLoadStates.LastRewardedClearLevel.ToString(), levelId);
            writer.Write<int>(SaveLoadStates.Money.ToString(), money);
            writer.Save();
        }

        public void SaveWheelCoins(int money, long spinUtcTicks, string fileName)
        {
            using var writer = ES3Writer.Create(new ES3Settings(fileName + ".es3"));
            writer.Write<int>(SaveLoadStates.Money.ToString(), money);
            writer.Write<long>(SaveLoadStates.DailyWheelLastSpinTicks.ToString(), spinUtcTicks);
            writer.Save();
        }

        public void SaveWheelEnergy(int energy, long nextRestoreUtcTicks, long spinUtcTicks, string fileName)
        {
            using var writer = ES3Writer.Create(new ES3Settings(fileName + ".es3"));
            writer.Write<int>(SaveLoadStates.Energy.ToString(), energy);
            writer.Write<long>(SaveLoadStates.EnergyNextRestoreTicks.ToString(), nextRestoreUtcTicks);
            writer.Write<long>(SaveLoadStates.DailyWheelLastSpinTicks.ToString(), spinUtcTicks);
            writer.Save();
        }
    }
}
