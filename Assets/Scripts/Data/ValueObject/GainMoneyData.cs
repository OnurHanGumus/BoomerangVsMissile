using System;
using System.Collections.Generic;
using UnityEngine;

namespace Data.ValueObject
{
    [Serializable]
    public class GainMoneyData
    {
        public List<int> GainMoneyList;

        [Header("Throw bonuses")]
        [Min(0)] public int ExploderCoins = 100;
        [Min(0)] public int ReturnHitCoins = 100;
        [Min(0)] public int CloseCallCoins = 25;
        [Min(0f)] public float CloseCallDistance = 1f;
    }
}
