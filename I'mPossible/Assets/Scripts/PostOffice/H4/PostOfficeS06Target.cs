using UnityEngine;

namespace ImPossible.PostOffice.H4
{
    /// <summary>Scene binding only; S06 owns availability and interaction.</summary>
    [DisallowMultipleComponent]
    public sealed class PostOfficeS06Target : MonoBehaviour
    {
        public PostOfficeS06Controller owner;
        [Tooltip("-1 is the bag; 0..2 are the three authored letters.")]
        public int letterIndex = -1;
    }
}
