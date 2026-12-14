using System;

namespace Enums
{
    [Serializable]
    public enum SaveLoadStates
    {
        Score,
        //Options
        SoundState,
        PitchState,
        Level,
        Money,
        BuyItem,
        SelectedItem,
        BoomerangUpgrades,
        Energy,
        EnergyNextRestoreTicks,
        DailyWheelLastSpinTicks,
        MusicVolume,
        LastRewardedClearLevel,
        WinsSinceRewardOffer,
        Language,
    }
}
