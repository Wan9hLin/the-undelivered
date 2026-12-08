using UnityEngine;

namespace ImPossible.PostOffice.S1
{
    public enum S1TargetKind { Letter, Stamp, Basket }

    public sealed class S1WorldTarget : MonoBehaviour
    {
        public S1TargetKind kind;
        public MailCategory category;
        public int letterIndex;

        private void Awake()
        {
            if (kind != S1TargetKind.Stamp) return;
            var visual = GetComponent<Renderer>();
            if (visual == null) return;
            visual.material.color = category switch
            {
                MailCategory.Deliver => new Color(0.25f, 0.70f, 0.45f),
                MailCategory.Hold => new Color(0.87f, 0.72f, 0.24f),
                MailCategory.Return => new Color(0.88f, 0.49f, 0.25f),
                _ => new Color(0.72f, 0.28f, 0.28f)
            };
        }
    }
}
