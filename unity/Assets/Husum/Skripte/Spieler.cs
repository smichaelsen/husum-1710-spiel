// Generische Spielfigur mit Verfolgerkamera (Third Person).
// WASD/Pfeile gehen, Shift rennen, Leertaste springen, Maus umsehen, Esc Maus freigeben.
using UnityEngine;

namespace Husum
{
    [RequireComponent(typeof(CharacterController))]
    public class Spieler : MonoBehaviour
    {
        public Transform kamera;
        public float gehen = 2.2f;
        public float rennen = 5.5f;
        public float sprung = 4.5f;
        public float schwerkraft = -15f;
        public float kameraAbstand = 5f;
        public float kameraHoehe = 1.6f;
        public float kameraSeitlich = 0.7f;   // Blick über die Schulter: Fadenkreuz nicht auf der Figur
        public float mausEmpfindlichkeit = 3f;

        // Vom Selbsttest gesetzt: ersetzt die Tastatureingabe, wenn nicht null.
        [System.NonSerialized] public bool selbsttest;
        [System.NonSerialized] public Vector2? autoEingabe;
        [System.NonSerialized] public bool autoRennen;

        float yaw;
        float pitch = 12f;
        float vy;
        float mausSperreBis;
        CharacterController cc;

        void Start()
        {
            cc = GetComponent<CharacterController>();
            yaw = transform.eulerAngles.y;
            SetzeMaus(true);
        }

        void SetzeMaus(bool gefangen)
        {
            // Beim Fangen meldet die Maus oft einen großen Sprung: kurz ignorieren
            if (gefangen) mausSperreBis = Time.unscaledTime + 0.3f;
            Cursor.lockState = gefangen ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !gefangen;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (Input.GetKeyDown(KeyCode.Escape)) SetzeMaus(Cursor.lockState != CursorLockMode.Locked);
            if (Input.GetMouseButtonDown(0) && Cursor.lockState != CursorLockMode.Locked) SetzeMaus(true);

            if (Cursor.lockState == CursorLockMode.Locked && !selbsttest && Time.unscaledTime > mausSperreBis)
            {
                yaw += Input.GetAxis("Mouse X") * mausEmpfindlichkeit;
                pitch = Mathf.Clamp(pitch - Input.GetAxis("Mouse Y") * mausEmpfindlichkeit, -20f, 70f);
            }

            Vector2 eingabe = autoEingabe ?? new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            bool renn = autoEingabe.HasValue ? autoRennen : Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);

            Quaternion blick = Quaternion.Euler(0f, yaw, 0f);
            Vector3 richtung = blick * Vector3.forward * eingabe.y + blick * Vector3.right * eingabe.x;
            if (richtung.sqrMagnitude > 1f) richtung.Normalize();
            if (richtung.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(richtung), 10f * dt);

            if (cc.isGrounded)
            {
                vy = -1f;
                if (Input.GetButtonDown("Jump")) vy = sprung;
            }
            vy += schwerkraft * dt;
            cc.Move((richtung * (renn ? rennen : gehen) + Vector3.up * vy) * dt);
        }

        void LateUpdate()
        {
            if (kamera == null) return;
            Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 drehpunkt = transform.position + Vector3.up * kameraHoehe + rot * Vector3.right * kameraSeitlich;
            Vector3 zurueck = rot * Vector3.back;
            float abstand = kameraAbstand;
            // Kamera nicht in Wände schieben
            if (Physics.SphereCast(drehpunkt, 0.25f, zurueck, out RaycastHit treffer, kameraAbstand, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                abstand = Mathf.Max(0.5f, treffer.distance - 0.1f);
            kamera.position = drehpunkt + zurueck * abstand;
            kamera.rotation = rot;
        }

        public void SetzeBlick(float yawGrad, float pitchGrad)
        {
            yaw = yawGrad;
            pitch = pitchGrad;
        }
    }
}
