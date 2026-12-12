using System.Collections.Generic;
using Data.ValueObject;
using Enums;
using UnityEngine;

namespace Controllers
{
    public sealed class ThrowBonusController
    {
        private readonly GainMoneyData _rates;
        private readonly Collider _safeArea;
        private readonly HashSet<Collider> _recallTargets = new HashSet<Collider>();
        private bool _inFlight;
        private int _exploderKills;
        private int _returnHits;
        private int _closeCalls;

        public ThrowBonusController(GainMoneyData rates, Collider safeArea)
        {
            _rates = rates;
            _safeArea = safeArea;
        }

        public void BeginThrow()
        {
            _inFlight = true;
            _exploderKills = 0;
            _returnHits = 0;
            _closeCalls = 0;
            _recallTargets.Clear();
        }

        public void OnRecallHit(Collider missile)
        {
            if (_inFlight && _recallTargets.Add(missile))
            {
                _returnHits++;
            }
        }

        public void OnPlayerMissileKill(Collider missile, MissileHitSource source)
        {
            if (!_inFlight) return;

            // A pooled collider may represent a new missile later in the same throw.
            _recallTargets.Remove(missile);
            if (source == MissileHitSource.Exploder)
            {
                _exploderKills++;
            }

            float clearance = missile.bounds.min.y - _safeArea.bounds.max.y;
            if (clearance > 0f && clearance <= _rates.CloseCallDistance)
            {
                _closeCalls++;
            }
        }

        public ThrowBonusData FinishThrow()
        {
            if (!_inFlight) return default;

            _inFlight = false;
            return new ThrowBonusData(_rates, _exploderKills, _returnHits, _closeCalls);
        }
    }
}
