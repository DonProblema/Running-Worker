using RunningWorker.Core;
using UnityEngine;

namespace RunningWorker.Gameplay
{
    /// <summary>Every skin, in the order the picker shows them. The first one is the default.</summary>
    [CreateAssetMenu(menuName = "Running Worker/Skin Catalog", fileName = "SkinCatalog")]
    public sealed class SkinCatalog : ScriptableObject
    {
        [SerializeField] private CharacterSkin[] skins = System.Array.Empty<CharacterSkin>();

        public int Count => skins.Length;

        public CharacterSkin this[int index] => skins[index];

        public SkinInfo[] ToInfos()
        {
            var infos = new SkinInfo[skins.Length];
            for (int i = 0; i < skins.Length; i++)
            {
                infos[i] = skins[i].ToInfo();
            }

            return infos;
        }
    }
}
