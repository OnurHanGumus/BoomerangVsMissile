using Data.ValueObject;
using UnityEngine;

namespace Data.UnityObject
{
    [CreateAssetMenu(fileName = "CD_BoomerangItem", menuName = "Boomerang/CD_BoomerangItem")]
    public class CD_BoomerangItem : ScriptableObject
    {
        public BoomerangItemData Data = new BoomerangItemData();
    }
}
