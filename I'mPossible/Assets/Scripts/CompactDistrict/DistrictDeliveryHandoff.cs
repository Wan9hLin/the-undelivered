using ImPossible.Shared;
using ImPossible.Shared.Capture;
using ImPossible.Shared.Session;
using ImPossible.CompactDistrict.Q1;
using UnityEngine;

namespace ImPossible.CompactDistrict
{
    public sealed class DistrictDeliveryHandoff : MonoBehaviour
    {
        private SharedGameSession session;
        private Q1DeliveryController q1;
        public bool CanEnterS07 => DistrictDeliverySession.ReadyForS07;

        public void Configure(Q1DeliveryController owner) { q1 = owner; Check(); }
        private void OnEnable()
        {
            session = SharedGameSession.Ensure();
            session.State.Changed += Changed;
            session.RunReset += Check;
            Check();
        }
        private void Changed(string _) => Check();
        private void Check()
        {
            if (q1 == null || !CanEnterS07 || DistrictDeliverySession.Get("FLAG_DISTRICT_EXIT_NOTIFIED")) return;
            DistrictDeliverySession.Set("FLAG_DISTRICT_EXIT_NOTIFIED", true);
            q1.NotifyDistrictReady();
        }
        public bool TryEnterS07()
        {
            if (!CanEnterS07) return false;
            session.EnterSegment("S07", "Entry"); return true;
        }
        // Removed stories and the new badge story have no current S08 memory mapping.
        public static string MemoryFor(DeliveryTaskId id) => id == DeliveryTaskId.Q1 ? MemoryCaptureService.Q1Mailbox : null;
        public static bool TryGetMemory(DeliveryTaskId id, out Texture2D image)
        {
            image = null;
            string memory = MemoryFor(id);
            return memory != null && MemoryCaptureService.TryGet(memory, out image);
        }
        private void OnDisable()
        {
            if (session != null) { session.State.Changed -= Changed; session.RunReset -= Check; }
        }
    }
}
