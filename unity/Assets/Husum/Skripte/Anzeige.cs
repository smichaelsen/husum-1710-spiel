// Bildschirmanzeige: Steuerung, Belegstufen-Modus (Taste B), Info zum anvisierten
// Bauteil (Taste I), Legende und Namensnennung.
using System.Collections.Generic;
using UnityEngine;

namespace Husum
{
    public class Anzeige : MonoBehaviour
    {
        public Camera kamera;
        public string titel = "Husum – Low-Fi-Build";
        public string untertitel = "";
        public string namensnennung = "";
        public string[] stufenIds = new string[0];
        public string[] stufenNamen = new string[0];
        public Color[] stufenFarben = new Color[0];

        public bool belegModus;
        public bool infoAn = true;

        BelegTeil[] teile;
        BelegTeil anvisiert;
        readonly Dictionary<Color, Texture2D> texturen = new Dictionary<Color, Texture2D>();
        GUIStyle klein, fett, box;

        void Start()
        {
            teile = FindObjectsByType<BelegTeil>(FindObjectsSortMode.None);
        }

        public void SetzeBelegModus(bool an)
        {
            belegModus = an;
            foreach (var t in teile) t.ZeigeBelegstufe(an);
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.B)) SetzeBelegModus(!belegModus);
            if (Input.GetKeyDown(KeyCode.I)) infoAn = !infoAn;

            anvisiert = null;
            if (kamera != null)
            {
                Ray strahl = kamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
                if (Physics.Raycast(strahl, out RaycastHit treffer, 120f, ~(1 << 2), QueryTriggerInteraction.Ignore))
                    anvisiert = treffer.collider.GetComponent<BelegTeil>();
            }
        }

        Texture2D Tex(Color c)
        {
            if (!texturen.TryGetValue(c, out var t))
            {
                t = new Texture2D(1, 1);
                t.SetPixel(0, 0, c);
                t.Apply();
                texturen[c] = t;
            }
            return t;
        }

        void Stile()
        {
            if (klein != null) return;
            klein = new GUIStyle(GUI.skin.label) { fontSize = 13, wordWrap = true, richText = true };
            klein.normal.textColor = Color.white;
            fett = new GUIStyle(klein) { fontSize = 16, fontStyle = FontStyle.Bold };
            box = new GUIStyle(GUI.skin.box);
            box.normal.background = Tex(new Color(0f, 0f, 0f, 0.6f));
        }

        void OnGUI()
        {
            Stile();
            float w = Screen.width, h = Screen.height;

            // Fadenkreuz
            GUI.DrawTexture(new Rect(w / 2 - 2, h / 2 - 2, 4, 4), Tex(Color.white));

            // Kopf
            GUILayout.BeginArea(new Rect(10, 10, 430, 140), box);
            GUILayout.Label(titel, fett);
            GUILayout.Label(untertitel, klein);
            GUILayout.Label("WASD gehen · Shift rennen · Leertaste springen · Maus umsehen\n" +
                            "B Belegstufen-Modus " + (belegModus ? "<b>an</b>" : "aus") +
                            " · I Info " + (infoAn ? "an" : "aus") + " · Esc Maus freigeben", klein);
            GUILayout.EndArea();

            // Legende
            if (belegModus)
            {
                var r = new Rect(10, 160, 230, 34 + 22 * stufenIds.Length);
                GUI.Box(r, GUIContent.none, box);
                GUI.Label(new Rect(r.x + 8, r.y + 6, 200, 20), "<b>Belegstufen</b>", klein);
                for (int i = 0; i < stufenIds.Length; i++)
                {
                    float y = r.y + 30 + 22 * i;
                    GUI.DrawTexture(new Rect(r.x + 10, y + 2, 14, 14), Tex(stufenFarben[i]));
                    GUI.Label(new Rect(r.x + 32, y, 190, 20), stufenNamen[i], klein);
                }
            }

            // Info zum anvisierten Teil
            if (infoAn && anvisiert != null)
            {
                float iw = Mathf.Min(460, w * 0.45f);
                string kopf = $"{anvisiert.featureId} · {anvisiert.teil}\nAttribut <b>{anvisiert.attribut}</b>: <b>{anvisiert.belegstufe}</b>";
                float innen = iw - 16;
                float ih = 16 + fett.CalcHeight(new GUIContent(anvisiert.featureName), innen)
                              + klein.CalcHeight(new GUIContent(kopf), innen) + 6
                              + klein.CalcHeight(new GUIContent(anvisiert.info), innen);
                ih = Mathf.Min(ih, h - 60);
                GUILayout.BeginArea(new Rect(w - iw - 10, 10, iw, ih), box);
                GUILayout.Label(anvisiert.featureName, fett);
                GUILayout.Label(kopf, klein);
                GUILayout.Space(6);
                GUILayout.Label(anvisiert.info, klein);
                GUILayout.EndArea();
            }

            // Namensnennung
            GUI.Label(new Rect(10, h - 26, w - 20, 22), namensnennung, klein);
        }
    }
}
