using UnityEngine;

namespace ImPossible.CompactDistrict.Q1
{
    /// <summary>World-space range and restrained hints, excluded from memory stills.</summary>
    public sealed class Q1NavigationPresenter : MonoBehaviour
    {
        private GameObject range;
        private GameObject doorMarker;
        private GameObject laundryHint;
        private GameObject mailboxHint;
        private Material lineMaterial;

        public void Initialize(Vector3 center, float radius, Vector3 door, Vector3 laundry,
            Vector3 mailbox)
        {
            range = new GameObject("Q1 Search Range");
            range.transform.SetParent(transform);
            var line = range.AddComponent<LineRenderer>();
            Shader shader = Shader.Find("Sprites/Default");
            if (shader != null)
            {
                lineMaterial = new Material(shader);
                line.material = lineMaterial;
            }
            line.useWorldSpace = true;
            line.positionCount = 65;
            line.startWidth = line.endWidth = 0.035f;
            line.startColor = line.endColor = new Color(0.8f, 0.72f, 0.46f, 0.45f);
            for (int i = 0; i < 65; i++)
            {
                float angle = i * Mathf.PI * 2f / 64f;
                line.SetPosition(i, new Vector3(center.x + Mathf.Cos(angle) * radius,
                    0.08f, center.z + Mathf.Sin(angle) * radius));
            }
            doorMarker = MakeDoorChevron(door + Vector3.up * 2.4f);
            laundryHint = MakeMarker("Laundry gentle hint", laundry + Vector3.up * 2.2f,
                0.09f, new Color(0.72f, 0.8f, 0.85f));
            mailboxHint = MakeMarker("Mailbox gentle hint", mailbox + Vector3.up * 0.45f,
                0.08f, new Color(0.86f, 0.77f, 0.62f));
            SetSearching();
        }

        private GameObject MakeMarker(string name, Vector3 position, float size, Color color)
        {
            var marker = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            marker.name = name;
            marker.transform.SetParent(transform);
            marker.transform.position = position;
            marker.transform.localScale = Vector3.one * size;
            Collider collider = marker.GetComponent<Collider>();
            if (collider != null) Destroy(collider);
            Renderer renderer = marker.GetComponent<Renderer>();
            var tint = new MaterialPropertyBlock();
            tint.SetColor("_BaseColor", color);
            tint.SetColor("_Color", color);
            renderer.SetPropertyBlock(tint);
            return marker;
        }

        private GameObject MakeDoorChevron(Vector3 position)
        {
            var marker = new GameObject("302 small downward marker");
            marker.transform.SetParent(transform);
            marker.transform.position = position;
            marker.transform.rotation = Quaternion.LookRotation(Vector3.right, Vector3.up);
            for (int side = -1; side <= 1; side += 2)
            {
                var stroke = GameObject.CreatePrimitive(PrimitiveType.Cube);
                stroke.transform.SetParent(marker.transform, false);
                stroke.transform.localPosition = new Vector3(side * 0.05f, 0.035f, 0f);
                stroke.transform.localRotation = Quaternion.Euler(0f, 0f, side * 45f);
                stroke.transform.localScale = new Vector3(0.025f, 0.14f, 0.025f);
                Destroy(stroke.GetComponent<Collider>());
                var tint = new MaterialPropertyBlock();
                tint.SetColor("_BaseColor", new Color(0.94f, 0.78f, 0.38f));
                tint.SetColor("_Color", new Color(0.94f, 0.78f, 0.38f));
                stroke.GetComponent<Renderer>().SetPropertyBlock(tint);
            }
            return marker;
        }

        public void SetSearching()
        {
            if (range != null) range.SetActive(true);
            if (doorMarker != null) doorMarker.SetActive(false);
            SetHints(false, false);
        }

        public void SetDoorReady()
        {
            if (range != null) range.SetActive(false);
            if (doorMarker != null) doorMarker.SetActive(true);
            SetHints(false, false);
        }

        public void SetComplete()
        {
            if (range != null) range.SetActive(false);
            if (doorMarker != null) doorMarker.SetActive(false);
            SetHints(false, false);
        }

        public void SetHints(bool laundry, bool mailbox)
        {
            if (laundryHint != null) laundryHint.SetActive(laundry);
            if (mailboxHint != null) mailboxHint.SetActive(mailbox);
        }

        private void OnDestroy()
        {
            if (lineMaterial != null) Destroy(lineMaterial);
        }
    }
}
