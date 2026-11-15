// Automatischer Lauftest für den Build.
// Aufruf: "HusumLowFi.app/Contents/MacOS/Husum Low-Fi" -batchmode -husum-selbsttest <Ordner>
// Läuft einige Sekunden vorwärts, rendert Bilder (normal und Belegstufen-Modus) über eine
// RenderTexture (funktioniert auch ohne Fenster, z. B. bei gesperrtem Bildschirm),
// schreibt das Ergebnis und beendet sich. Die Bildschirmanzeige (OnGUI) fehlt auf den Bildern.
using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace Husum
{
    public class SelbstTest : MonoBehaviour
    {
        public Spieler spieler;
        public Anzeige anzeige;

        void Start()
        {
            string[] args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "-husum-selbsttest");
            if (i < 0) return;
            Application.targetFrameRate = 60;
            spieler.selbsttest = true;
            string ordner = i + 1 < args.Length ? args[i + 1] : Application.persistentDataPath;
            StartCoroutine(Ablauf(ordner));
        }

        void Foto(string pfad)
        {
            Camera cam = anzeige.kamera;
            const int w = 1280, h = 720;
            var rt = new RenderTexture(w, h, 24);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            cam.targetTexture = null;
            RenderTexture.active = null;
            File.WriteAllBytes(pfad, tex.EncodeToPNG());
            Destroy(rt);
            Destroy(tex);
        }

        IEnumerator Ablauf(string ordner)
        {
            Directory.CreateDirectory(ordner);
            yield return new WaitForSeconds(1.0f);
            Vector3 start = spieler.transform.position;
            Debug.Log($"HUSUM-SELBSTTEST start={start}");
            Foto(Path.Combine(ordner, "1_start.png"));
            yield return new WaitForSeconds(0.5f);

            spieler.autoEingabe = new Vector2(0f, 1f);
            spieler.autoRennen = false;
            yield return new WaitForSeconds(3.0f);
            spieler.autoEingabe = new Vector2(0f, 0f);
            yield return new WaitForSeconds(0.3f);
            Vector3 ende = spieler.transform.position;
            float strecke = Vector3.Distance(new Vector3(start.x, 0, start.z), new Vector3(ende.x, 0, ende.z));
            Debug.Log($"HUSUM-SELBSTTEST ende={ende} strecke={strecke:F2} m boden_y={ende.y:F2}");
            Foto(Path.Combine(ordner, "2_gelaufen.png"));
            if (!Application.isBatchMode)
                ScreenCapture.CaptureScreenshot(Path.Combine(ordner, "2b_fenster_mit_anzeige.png"));
            yield return new WaitForSeconds(0.5f);

            anzeige.SetzeBelegModus(true);
            yield return new WaitForSeconds(0.5f);
            Foto(Path.Combine(ordner, "3_belegstufen.png"));
            if (!Application.isBatchMode)
                ScreenCapture.CaptureScreenshot(Path.Combine(ordner, "3b_fenster_belegstufen.png"));
            yield return new WaitForSeconds(0.5f);

            // Übersicht schräg von oben auf den Nullpunkt (nahe der Kirche)
            Transform kt = anzeige.kamera.transform;
            kt.position = new Vector3(-110f, 70f, -95f);
            kt.LookAt(new Vector3(0f, 12f, 0f));
            Foto(Path.Combine(ordner, "5_ueberblick_belegstufen.png"));
            anzeige.SetzeBelegModus(false);
            Foto(Path.Combine(ordner, "4_ueberblick.png"));
            yield return new WaitForSeconds(0.2f);

            // Ansichten der Marienkirche (GEB-0001), aus ihrer Ausdehnung berechnet
            var kirche = new Bounds();
            bool gefunden = false;
            foreach (var t in FindObjectsByType<BelegTeil>(FindObjectsSortMode.None))
            {
                if (t.featureId != "GEB-0001") continue;
                var r = t.GetComponent<Renderer>();
                if (!gefunden) { kirche = r.bounds; gefunden = true; } else kirche.Encapsulate(r.bounds);
            }
            if (gefunden)
            {
                Vector3 m = kirche.center;
                void Ansicht(string datei, float azimut, float abstand, float hoehe, float zielHoehe)
                {
                    float a = azimut * Mathf.Deg2Rad;
                    kt.position = new Vector3(m.x + Mathf.Sin(a) * abstand, hoehe, m.z + Mathf.Cos(a) * abstand);
                    kt.LookAt(new Vector3(m.x, zielHoehe, m.z));
                    Foto(Path.Combine(ordner, datei));
                }
                Ansicht("6_kirche_suedwest.png", 220f, 150f, 48f, 22f);
                Ansicht("7_kirche_sued.png", 165f, 120f, 30f, 22f);
                // Straßenblick vom Startpunkt (liegt auf einer Straße mit freier Sicht)
                kt.position = start + new Vector3(0f, 1.7f, 0f);
                kt.LookAt(new Vector3(m.x, 22f, m.z));
                Foto(Path.Combine(ordner, "8_kirche_strassenblick.png"));
            }
            yield return new WaitForSeconds(0.2f);

            // Fassaden aus Straßenhöhe: Haus mit Tür (Stufe) nächst dem Startpunkt
            BelegTeil stufe = null;
            float bestAbstand = float.MaxValue;
            foreach (var t in FindObjectsByType<BelegTeil>(FindObjectsSortMode.None))
            {
                if (t.teil != "Stufe") continue;
                float d = Vector3.Distance(t.GetComponent<Renderer>().bounds.center, start);
                if (d < bestAbstand) { bestAbstand = d; stufe = t; }
            }
            if (stufe != null)
            {
                var haus = new Bounds();
                bool erstes = true;
                foreach (var t in FindObjectsByType<BelegTeil>(FindObjectsSortMode.None))
                {
                    if (t.featureId != stufe.featureId || t.teil != "Mauern") continue;
                    var b = t.GetComponent<Renderer>().bounds;
                    if (erstes) { haus = b; erstes = false; } else haus.Encapsulate(b);
                }
                Vector3 s = stufe.GetComponent<Renderer>().bounds.center;
                Vector3 raus = new Vector3(s.x - haus.center.x, 0f, s.z - haus.center.z).normalized;
                Vector3 quer = Vector3.Cross(Vector3.up, raus);
                kt.position = new Vector3(s.x, 0f, s.z) + raus * 7f + Vector3.up * 1.7f;
                kt.LookAt(new Vector3(s.x, 3.2f, s.z));
                Foto(Path.Combine(ordner, "9_haus_nah.png"));
                kt.position = new Vector3(s.x, 0f, s.z) + raus * 4f + quer * 14f + Vector3.up * 1.7f;
                kt.LookAt(new Vector3(s.x, 3.5f, s.z) - quer * 4f);
                Foto(Path.Combine(ordner, "10_strasse.png"));
                Debug.Log($"HUSUM-SELBSTTEST Fassadenansicht {stufe.featureId}");
            }
            yield return new WaitForSeconds(0.2f);

            bool ok =strecke > 3f && ende.y > -0.5f && ende.y < 2f;
            Debug.Log(ok ? "HUSUM-SELBSTTEST OK" : "HUSUM-SELBSTTEST FEHLER");
            File.WriteAllText(Path.Combine(ordner, "ergebnis.txt"),
                $"{(ok ? "OK" : "FEHLER")}\nstart={start}\nende={ende}\nstrecke={strecke:F2}\n");
            Application.Quit(ok ? 0 : 1);
        }
    }
}
