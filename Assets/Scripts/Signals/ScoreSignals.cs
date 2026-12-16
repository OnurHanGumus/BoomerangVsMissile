using Data.ValueObject;
using Enums;
using Extensions;
using System;
using UnityEngine.Events;

namespace Signals
{
    public class ScoreSignals : MonoSingleton<ScoreSignals>
    {
        public Func<int> onGetMoney = delegate { return 0; };
        public Func<int> onGetScore = delegate { return 0; };
        public Func<int> onGetLastLevelReward = delegate { return 0; };
        public Func<int> onGetLevelRewardBoostTotal = delegate { return 0; };
        public Func<int, int> onTryClaimLevelRewardBoost = delegate { return 0; };

        public UnityAction<ScoreTypeEnums, int> onScoreIncrease = delegate { };
        public UnityAction<ScoreTypeEnums, int> onScoreDecrease = delegate { };
        public UnityAction<int> onHighScoreChanged = delegate { };
        public UnityAction<int, int> onGrantLevelReward = delegate { };
        public UnityAction<int> onLevelRewardGranted = delegate { };
        public UnityAction<ThrowBonusData> onThrowBonusGranted = delegate { };
        public UnityAction onLevelRewardBoostClaimed = delegate { };
    }
}
