// Erzeugt die Szene aus Assets/Husum/Generiert/husum_lowfi.json und baut den Mac-Build.
// Menü: Husum → Szene erzeugen / Mac-Build erzeugen
// Batch: Unity -batchmode -quit -projectPath unity -executeMethod Husum.HusumAufbau.BauenMac
// Alles unter Assets/Husum/Generiert/ wird bei jedem Lauf neu erzeugt. Dort nichts von
// Hand ändern: Änderungen am Modell entstehen nur über die Feature-Dateien.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Husum
{
    public static class HusumAufbau
    {
        const string Ordner = "Assets/Husum/Generiert";
        const string JsonPfad = Ordner + "/husum_lowfi.json";
        const string SzenenPfad = Ordner + "/HusumLowFi.unity";
        const string NetzPfad = Ordner + "/Netze.asset";
        const string MatOrdner = Ordner + "/Materialien";
        const string BuildPfad = "Build/HusumLowFi.app";
        const string TexturOrdner = "Assets/Husum/Texturen";

        static readonly Dictionary<string, string> Farben = new Dictionary<string, string>
        {
            { "boden", "#8d8f63" },
            { "pflaster", "#8e8a80" },
            { "belag_feldstein", "#8c8478" },
            { "belag_erde", "#8a7458" },
            { "mauer_backstein", "#9c4a32" },
            { "mauer_backstein_hell", "#b77756" },
            { "mauer_fachwerk", "#d9cfb4" },
            { "mauer_holz", "#7d5a3a" },
            { "dach_ziegel", "#8a3324" },
            { "dach_reet", "#9b8456" },
            { "figur_kleidung", "#2d3e5c" },
            { "figur_haut", "#e0b394" },
            { "stufe_keine", "#777777" },
            { "fenster", "#23272e" },
            { "tuer", "#4e3420" },
            // Fassadenbausteine der parametrischen Häuser (E-029, Darstellungsregeln, erfunden)
            { "rahmen", "#4a3a2c" },
            { "glas", "#ffffff" },
            { "werkstein", "#9a958a" },
            { "mauer_sockel", "#7a3a2a" },
            { "rinnstein", "#6f6a62" },
        };

        // Bodenbeläge, deren Kachelmuster ein großflächiges Rauschen aufbricht (E-030)
        static readonly Dictionary<string, float> Bodenrauschen = new Dictionary<string, float>
        {
            { "boden", 53f }, { "belag_erde", 23f }, { "belag_feldstein", 29f }, { "rinnstein", 17f },
        };

        // Teile, die nur eine Darstellungsregel zeigen (kein Feature-Attribut): Belegstufe erfunden
        const string Darstellungsregel = "darstellungsregel";
        const string DarstellungsregelInfo = "<b>Darstellungsregel</b> (E-029): Form von Fenstern, Türen, Sockel und Gesimsen ist "
            + "erfunden, ohne Quelle (schema/haustypen.yaml, darstellung_regeln).\n\n";
        const string BodenregelInfo = "<b>Darstellungsregel</b> (E-030): Ränder, Erdstreifen und Rinnsteine der Straßen sind "
            + "erfunden, ohne Quelle (schema/haustypen.yaml, darstellung_boden).\n\n";
        static readonly HashSet<string> OhneKollider = new HashSet<string> { "rahmen", "glas", "tuer", "mauer_sockel" };

        // Bleiverglasung mit Rautenfeldern, prozedural erzeugt (keine Fremdtextur).
        // Eine Kachel = eine Raute, 0,14 × 0,20 m; Alpha = Glätte (Glas glänzt, Blei kaum).
        // Kachelbares, weiches Helligkeitsrauschen (Wertrauschen, drei Oktaven), Mittelwert 0,5.
        // Als Detailtextur (×2) gelegt, bricht es sichtbare Wiederholungen der Bodentexturen auf.
        static Texture2D Rauschtextur()
        {
            const int n = 256;
            var rnd = new System.Random(1710);
            float[,] Gitter(int g)
            {
                var w = new float[g, g];
                for (int y = 0; y < g; y++) for (int x = 0; x < g; x++) w[x, y] = (float)rnd.NextDouble();
                return w;
            }
            float Glatt(float t) => t * t * (3f - 2f * t);
            float Wert(float[,] w, int g, float u, float v)
            {
                float x = u * g, y = v * g;
                int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
                float fx = Glatt(x - x0), fy = Glatt(y - y0);
                int xa = ((x0 % g) + g) % g, ya = ((y0 % g) + g) % g, xb = (xa + 1) % g, yb = (ya + 1) % g;
                return Mathf.Lerp(Mathf.Lerp(w[xa, ya], w[xb, ya], fx), Mathf.Lerp(w[xa, yb], w[xb, yb], fx), fy);
            }
            var oktaven = new[] { (4, 0.55f), (9, 0.3f), (23, 0.15f) };
            var gitter = oktaven.Select(o => Gitter(o.Item1)).ToArray();
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, true) { name = "bodenrauschen", wrapMode = TextureWrapMode.Repeat };
            var px = new Color[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float v = 0f;
                    for (int o = 0; o < oktaven.Length; o++)
                        v += oktaven[o].Item2 * Wert(gitter[o], oktaven[o].Item1, (float)x / n, (float)y / n);
                    float h = 0.5f + (v - 0.5f) * 0.3f;           // etwa 0,43 … 0,57 → ±14 % Helligkeit
                    px[y * n + x] = new Color(h, h * 0.995f, h * 0.985f, 1f);
                }
            tex.SetPixels(px);
            tex.Apply(true);
            AssetDatabase.CreateAsset(tex, $"{MatOrdner}/bodenrauschen.asset");
            return tex;
        }

        static void BodenMaterialien(Dictionary<string, Material> mats)
        {
            var rauschen = Rauschtextur();
            foreach (var kv in Bodenrauschen)
            {
                if (!mats.TryGetValue(kv.Key, out var m)) continue;
                m.SetTexture("_DetailAlbedoMap", rauschen);
                m.SetTextureScale("_DetailAlbedoMap", new Vector2(1f / kv.Value, 1f / kv.Value));
                m.EnableKeyword("_DETAIL_MULX2");
                EditorUtility.SetDirty(m);
            }
            // Rinnstein: dunkler und feucht glänzend
            if (mats.TryGetValue("rinnstein", out var r))
            {
                r.SetFloat("_Glossiness", 0.55f);
                EditorUtility.SetDirty(r);
            }
        }

        static void GlasMaterial(Dictionary<string, Material> mats)
        {
            const int n = 128;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, true) { name = "bleiglas", wrapMode = TextureWrapMode.Repeat };
            var px = new Color[n * n];
            var blei = new Color(0.16f, 0.16f, 0.17f, 0.25f);
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float u = (x + 0.5f) / n, v = (y + 0.5f) / n;
                    float r = Mathf.Abs(u - 0.5f) * 2f + Mathf.Abs(v - 0.5f) * 2f;   // 1 = Rautenkante
                    float kante = Mathf.Abs(r - 1f);
                    // leichte Unregelmäßigkeit je Scheibe (innen/außen), wie bei mundgeblasenem Glas
                    float ton = r < 1f ? 0.0f : 0.03f;
                    var glas = new Color(0.20f + ton, 0.25f + ton, 0.24f + ton, 0.92f);
                    px[y * n + x] = kante < 0.06f ? blei : glas;
                }
            tex.SetPixels(px);
            tex.Apply(true);
            AssetDatabase.CreateAsset(tex, $"{MatOrdner}/bleiglas.asset");
            var m = mats["glas"];
            m.mainTexture = tex;
            m.mainTextureScale = new Vector2(1f / 0.14f, 1f / 0.20f);
            m.SetFloat("_Metallic", 0.1f);
            m.SetFloat("_SmoothnessTextureChannel", 1f);
            m.EnableKeyword("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A");
            m.SetFloat("_GlossMapScale", 0.95f);
            EditorUtility.SetDirty(m);
        }

        [MenuItem("Husum/Szene erzeugen")]
        public static void SzeneErzeugen()
        {
            Erzeugen();
        }

        [MenuItem("Husum/Mac-Build erzeugen")]
        public static void BauenMacMenue()
        {
            Erzeugen();
            Bauen();
        }

        // Für -executeMethod. Beendet Unity mit Exit-Code 1 bei Fehlern.
        public static void BauenMac()
        {
            try
            {
                Erzeugen();
                bool ok = Bauen();
                EditorApplication.Exit(ok ? 0 : 1);
            }
            catch (Exception e)
            {
                Debug.LogError("HUSUM-BUILD Fehler: " + e);
                EditorApplication.Exit(1);
            }
        }

        static Color Farbe(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out var c);
            return c;
        }

        static Material Mat(string name, Color farbe, Dictionary<string, Material> cache)
        {
            if (cache.TryGetValue(name, out var m)) return m;
            m = new Material(Shader.Find("Standard")) { name = name, color = farbe };
            m.SetFloat("_Glossiness", 0.08f);
            AssetDatabase.CreateAsset(m, $"{MatOrdner}/{name}.mat");
            cache[name] = m;
            return m;
        }

        // Texturierte Materialien (Herkunft: Assets/Husum/Texturen/herkunft.yaml). Rückgabe: Kachelgröße je Material.
        static Dictionary<string, Vector2> TexturenAnwenden(Textur[] texturen, Dictionary<string, Material> mats)
        {
            var kacheln = new Dictionary<string, Vector2>();
            if (texturen == null) return kacheln;
            foreach (var t in texturen)
            {
                string basis = $"{TexturOrdner}/{t.id}/{t.id}_1K-JPG_";
                string normalPfad = basis + "NormalGL.jpg";
                if (AssetImporter.GetAtPath(normalPfad) is TextureImporter ni && ni.textureType != TextureImporterType.NormalMap)
                {
                    ni.textureType = TextureImporterType.NormalMap;
                    ni.SaveAndReimport();
                }
                var farbe = AssetDatabase.LoadAssetAtPath<Texture2D>(basis + "Color.jpg");
                if (farbe == null) { Debug.LogWarning("HUSUM-BUILD Textur fehlt: " + basis); continue; }
                if (!mats.TryGetValue(t.material, out var m)) m = Mat(t.material, Color.white, mats);
                m.color = !string.IsNullOrEmpty(t.toenung) && ColorUtility.TryParseHtmlString(t.toenung, out var ton) ? ton : Color.white;
                m.mainTexture = farbe;
                float kx = t.kachel_m, ky = t.kachel_y_m > 0 ? t.kachel_y_m : t.kachel_m;
                m.mainTextureScale = new Vector2(1f / kx, 1f / ky);   // UVs sind in Metern
                var normal = AssetDatabase.LoadAssetAtPath<Texture2D>(normalPfad);
                if (normal != null)
                {
                    m.SetTexture("_BumpMap", normal);
                    m.EnableKeyword("_NORMALMAP");
                }
                var ao = AssetDatabase.LoadAssetAtPath<Texture2D>(basis + "AmbientOcclusion.jpg");
                if (ao != null) m.SetTexture("_OcclusionMap", ao);
                var hoehe = AssetDatabase.LoadAssetAtPath<Texture2D>(basis + "Displacement.jpg");
                if (hoehe != null)
                {
                    m.SetTexture("_ParallaxMap", hoehe);
                    m.SetFloat("_Parallax", 0.025f);
                    m.EnableKeyword("_PARALLAXMAP");
                }
                EditorUtility.SetDirty(m);
                kacheln[t.material] = new Vector2(kx, ky);
            }
            return kacheln;
        }

        // Setzt eine FBX-Landmarke an ihren Referenzpunkt. Objektnamen aus Blender: „Teil__Attribut__Material“.
        static void LandmarkeSetzen(Landmarke lm, Dictionary<string, FeatureInfo> features, Transform eltern,
                                    Dictionary<string, Material> mats, Dictionary<string, Material> stufenMats)
        {
            var vorlage = AssetDatabase.LoadAssetAtPath<GameObject>(lm.fbx);
            if (vorlage == null) { Debug.LogWarning("HUSUM-BUILD Landmarke fehlt: " + lm.fbx); return; }
            features.TryGetValue(lm.feature_id, out var f);
            var go = UnityEngine.Object.Instantiate(vorlage);
            go.name = f != null ? $"{f.id} {f.name}" : lm.feature_id;
            go.transform.SetParent(eltern, false);
            go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);

            // Ausrichtung aus der Geometrie bestimmen: Turm → Chor muss in Richtung achse_grad zeigen
            Vector3 Mitte(string teil)
            {
                foreach (var r in go.GetComponentsInChildren<Renderer>())
                    if (r.name.StartsWith(teil + "__")) return r.bounds.center;
                return Vector3.zero;
            }
            Vector3 richtung = Mitte("Chor") - Mitte("Westturm");
            richtung.y = 0f;
            float ist = Mathf.Atan2(richtung.x, richtung.z) * Mathf.Rad2Deg;
            go.transform.rotation = Quaternion.Euler(0f, lm.achse_grad - ist, 0f);
            go.transform.position = new Vector3(lm.x, 0f, lm.z);

            var stufen = new Dictionary<string, string>();
            if (f != null) foreach (var a in f.attribute) stufen[a.name] = a.belegstufe;
            var gesamt = new Bounds(go.transform.position, Vector3.zero);
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>())
            {
                string[] teile = r.name.Split(new[] { "__" }, StringSplitOptions.None);
                string teil = teile[0], attribut = teile.Length > 1 ? teile[1] : "", material = teile.Length > 2 ? teile[2] : "";
                mats.TryGetValue(material, out var mat);
                r.sharedMaterial = mat != null ? mat : mats["stufe_keine"];
                r.gameObject.isStatic = true;
                var mf = r.GetComponent<MeshFilter>();
                if (mf != null && r.GetComponent<Collider>() == null) r.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
                stufen.TryGetValue(attribut, out var stufe);
                var bt = r.gameObject.AddComponent<BelegTeil>();
                bt.featureId = lm.feature_id;
                bt.featureName = f != null ? f.name : lm.feature_id;
                bt.teil = teil;
                bt.attribut = attribut;
                bt.belegstufe = stufe ?? "unbekannt";
                bt.normalMaterial = r.sharedMaterial;
                bt.stufenMaterial = stufe != null && stufenMats.TryGetValue(stufe, out var sm) ? sm : mats["stufe_keine"];
                bt.info = InfoText(f);
                gesamt.Encapsulate(r.bounds);
            }
            Debug.Log($"HUSUM-BUILD Landmarke {lm.feature_id}: Drehung {lm.achse_grad - ist:F1}°, Ausdehnung {gesamt.size}");
        }

        // Setzt eine FBX mit vielen Gebäuden. Die Achsen werden über zwei Kalibriermarker bestimmt
        // (Blender: X = Ost, Y = Nord bei 100 m); danach werden die Marker entfernt.
        static void GruppeSetzen(Gruppe g, Dictionary<string, FeatureInfo> features, Transform eltern,
                                 Dictionary<string, Material> mats, Dictionary<string, Material> stufenMats)
        {
            var vorlage = AssetDatabase.LoadAssetAtPath<GameObject>(g.fbx);
            if (vorlage == null) { Debug.LogWarning("HUSUM-BUILD Gruppe fehlt: " + g.fbx); return; }
            var go = UnityEngine.Object.Instantiate(vorlage);
            go.name = System.IO.Path.GetFileNameWithoutExtension(g.fbx);
            go.transform.SetParent(eltern, false);
            Renderer kx = null, ky = null;
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                if (r.name.StartsWith("Kalibrierung_X")) kx = r;
                if (r.name.StartsWith("Kalibrierung_Y")) ky = r;
            }
            if (kx == null || ky == null) { Debug.LogError("HUSUM-BUILD Kalibrierung fehlt in " + g.fbx); return; }
            float bester = float.MaxValue; Quaternion rot = Quaternion.identity; Vector3 skala = Vector3.one;
            foreach (bool spiegeln in new[] { false, true })
                for (int w = 0; w < 360; w += 90)
                {
                    go.transform.localScale = spiegeln ? new Vector3(-1, 1, 1) : Vector3.one;
                    go.transform.rotation = Quaternion.Euler(0, w, 0);
                    go.transform.position = Vector3.zero;
                    float f = Vector3.Distance(Flach(kx.bounds.center), new Vector3(100, 0, 0))
                            + Vector3.Distance(Flach(ky.bounds.center), new Vector3(0, 0, 100));
                    if (f < bester) { bester = f; rot = go.transform.rotation; skala = go.transform.localScale; }
                }
            go.transform.localScale = skala;
            go.transform.rotation = rot;
            Debug.Log($"HUSUM-BUILD Gruppe {go.name}: Drehung {rot.eulerAngles.y:F0}°, Spiegelung {(skala.x < 0 ? "ja" : "nein")}, Restfehler {bester:F2} m");
            UnityEngine.Object.DestroyImmediate(kx.gameObject);
            UnityEngine.Object.DestroyImmediate(ky.gameObject);

            int n = 0;
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>())
            {
                string[] teile = r.name.Split(new[] { "__" }, StringSplitOptions.None);
                if (teile.Length < 4) continue;
                string fid = teile[0], teil = teile[1], attribut = teile[2], material = teile[3];
                features.TryGetValue(fid, out var f);
                mats.TryGetValue(material, out var mat);
                r.sharedMaterial = mat != null ? mat : mats["stufe_keine"];
                r.gameObject.isStatic = true;
                var mf = r.GetComponent<MeshFilter>();
                if (mf != null && r.GetComponent<Collider>() == null && !OhneKollider.Contains(material))
                    r.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
                string stufe = null;
                bool regel = attribut == Darstellungsregel;
                if (regel) stufe = "erfunden";
                else if (f != null) foreach (var a in f.attribute) if (a.name == attribut) stufe = a.belegstufe;
                var bt = r.gameObject.AddComponent<BelegTeil>();
                bt.featureId = fid;
                bt.featureName = f != null ? f.name : fid;
                bt.teil = teil;
                bt.attribut = attribut;
                bt.belegstufe = stufe ?? "unbekannt";
                bt.normalMaterial = r.sharedMaterial;
                bt.stufenMaterial = stufe != null && stufenMats.TryGetValue(stufe, out var sm) ? sm : mats["stufe_keine"];
                bt.info = (regel ? DarstellungsregelInfo : "") + InfoText(f);
                n++;
            }
            Debug.Log($"HUSUM-BUILD Gruppe {go.name}: {n} Teile verknüpft");
        }

        static Vector3 Flach(Vector3 v) => new Vector3(v.x, 0f, v.z);

        static string InfoText(FeatureInfo f)
        {
            if (f == null) return "Keine Daten (Boden).";
            var sb = new StringBuilder();
            foreach (var a in f.attribute)
            {
                sb.Append($"<b>{a.name}</b>: {a.belegstufe} · {a.pruefstatus} · {a.autor} · {a.quellen}\n");
                if (!string.IsNullOrEmpty(a.text))
                {
                    string t = a.text.Length > 160 ? a.text.Substring(0, 157) + "…" : a.text;
                    sb.Append($"   {t}\n");
                }
            }
            return sb.ToString();
        }

        public static void Erzeugen()
        {
            if (!File.Exists(JsonPfad))
                throw new FileNotFoundException("Zuerst tools/export_unity.py ausführen.", JsonPfad);
            var daten = JsonUtility.FromJson<HusumDatei>(File.ReadAllText(JsonPfad));

            // Alte Erzeugnisse entfernen (JSON bleibt)
            foreach (var p in new[] { SzenenPfad, NetzPfad }) AssetDatabase.DeleteAsset(p);
            AssetDatabase.DeleteAsset(MatOrdner);
            AssetDatabase.CreateFolder(Ordner, "Materialien");

            var szene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            var mats = new Dictionary<string, Material>();
            foreach (var kv in Farben) Mat(kv.Key, Farbe(kv.Value), mats);
            var kacheln = TexturenAnwenden(daten.texturen, mats);
            GlasMaterial(mats);
            BodenMaterialien(mats);
            var stufenMats = new Dictionary<string, Material>();
            foreach (var s in daten.belegstufen) stufenMats[s.id] = Mat("stufe_" + s.id, Farbe(s.farbe), mats);

            var features = daten.features.ToDictionary(f => f.id, f => f);
            var wurzel = new GameObject("Husum");
            var gruppen = new Dictionary<string, Transform>();

            // Netze in einer Asset-Datei sammeln
            Mesh netzAsset = null;
            int nr = 0;
            foreach (var t in daten.teile)
            {
                var netz = new Mesh { name = $"{(string.IsNullOrEmpty(t.feature_id) ? "Boden" : t.feature_id)}_{nr++}_{t.teil}" };
                var v = new Vector3[t.vertices.Length / 3];
                for (int i = 0; i < v.Length; i++) v[i] = new Vector3(t.vertices[3 * i], t.vertices[3 * i + 1], t.vertices[3 * i + 2]);
                netz.indexFormat = v.Length > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
                netz.vertices = v;
                netz.triangles = t.triangles;
                if (kacheln.ContainsKey(t.material))
                {
                    // Planare Welt-UVs in Metern; die Kachelgröße steckt in der Texturskalierung des Materials
                    var uv = new Vector2[v.Length];
                    for (int i = 0; i < v.Length; i++) uv[i] = new Vector2(v[i].x, v[i].z);
                    netz.uv = uv;
                }
                netz.RecalculateNormals();
                netz.RecalculateBounds();
                if (netzAsset == null) { AssetDatabase.CreateAsset(netz, NetzPfad); netzAsset = netz; }
                else AssetDatabase.AddObjectToAsset(netz, NetzPfad);

                features.TryGetValue(t.feature_id ?? "", out var f);
                string gruppenName = f != null ? $"{f.id} {f.name}" : "Boden";
                if (!gruppen.TryGetValue(gruppenName, out var gruppe))
                {
                    gruppe = new GameObject(gruppenName).transform;
                    gruppe.SetParent(wurzel.transform, false);
                    gruppen[gruppenName] = gruppe;
                }
                var go = new GameObject(t.teil);
                go.transform.SetParent(gruppe, false);
                go.isStatic = true;
                go.AddComponent<MeshFilter>().sharedMesh = netz;
                var mr = go.AddComponent<MeshRenderer>();
                mats.TryGetValue(t.material, out var mat);
                mr.sharedMaterial = mat != null ? mat : mats["stufe_keine"];
                // Alle Teile bekommen einen Collider, damit sie anvisierbar sind (Info-Anzeige).
                // Bodenbeläge liegen nur wenige Zentimeter über dem Boden.
                go.AddComponent<MeshCollider>().sharedMesh = netz;
                var bt = go.AddComponent<BelegTeil>();
                bt.featureId = t.feature_id;
                bt.featureName = f != null ? f.name : "Boden (keine Daten)";
                bt.teil = t.teil;
                bt.attribut = t.attribut;
                bt.belegstufe = t.belegstufe;
                bt.normalMaterial = mr.sharedMaterial;
                bt.stufenMaterial = stufenMats.TryGetValue(t.belegstufe, out var sm) ? sm : mats["stufe_keine"];
                bt.info = (t.attribut == Darstellungsregel ? BodenregelInfo : "") + InfoText(f);
            }

            // Einzelmodelle aus Blender (Landmarken)
            if (daten.landmarken != null)
                foreach (var lm in daten.landmarken)
                    LandmarkeSetzen(lm, features, wurzel.transform, mats, stufenMats);

            // Gruppen parametrischer Gebäude aus Blender (Objektnamen „ID__Teil__Attribut__Material“)
            if (daten.gruppen != null)
                foreach (var g in daten.gruppen)
                    GruppeSetzen(g, features, wurzel.transform, mats, stufenMats);

            // Licht, Himmel, Nebel
            var licht = UnityEngine.Object.FindFirstObjectByType<Light>();
            licht.transform.rotation = Quaternion.Euler(42f, -35f, 0f);
            licht.intensity = 1.1f;
            licht.shadows = LightShadows.Soft;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            // Dunst bis zum Horizont; Boden des Himmels in Dunstfarbe, damit keine Kante entsteht (E-030)
            var dunst = new Color(0.76f, 0.80f, 0.84f);
            RenderSettings.fogColor = dunst;
            RenderSettings.fogStartDistance = 90f;
            RenderSettings.fogEndDistance = 1400f;
            var himmel = new Material(Shader.Find("Skybox/Procedural")) { name = "himmel" };
            himmel.SetColor("_GroundColor", dunst);
            himmel.SetFloat("_AtmosphereThickness", 0.85f);
            himmel.SetFloat("_Exposure", 1.15f);
            AssetDatabase.CreateAsset(himmel, $"{MatOrdner}/himmel.mat");
            RenderSettings.skybox = himmel;

            // Spielfigur
            var kamera = Camera.main;
            kamera.nearClipPlane = 0.1f;
            kamera.farClipPlane = 2600f;
            var spielerGo = new GameObject("Spieler");
            spielerGo.layer = 2; // Ignore Raycast
            spielerGo.transform.position = new Vector3(daten.meta.start.x, 0.1f, daten.meta.start.z);
            spielerGo.transform.rotation = Quaternion.Euler(0f, daten.meta.start.blick_grad, 0f);
            var cc = spielerGo.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.3f;
            cc.center = new Vector3(0f, 0.9f, 0f);
            cc.stepOffset = 0.35f;
            cc.minMoveDistance = 0f;
            Figur(spielerGo.transform, mats["figur_kleidung"], mats["figur_haut"]);
            var spieler = spielerGo.AddComponent<Spieler>();
            spieler.kamera = kamera.transform;
            kamera.transform.position = spielerGo.transform.position + new Vector3(0, 2.5f, -5f);

            // Anzeige und Selbsttest
            var ui = new GameObject("Anzeige");
            var anzeige = ui.AddComponent<Anzeige>();
            anzeige.kamera = kamera;
            anzeige.titel = daten.meta.titel;
            anzeige.untertitel = $"Stichjahr {daten.meta.stichjahr} ({daten.meta.stichjahr_status}) · {daten.meta.hinweis}\n" +
                                 $"Daten-Stand {daten.meta.commit}, erzeugt {daten.meta.erzeugt_am}";
            anzeige.namensnennung = daten.meta.namensnennung;
            anzeige.stufenIds = daten.belegstufen.Select(s => s.id).ToArray();
            anzeige.stufenNamen = daten.belegstufen.Select(s => s.bezeichnung).ToArray();
            anzeige.stufenFarben = daten.belegstufen.Select(s => Farbe(s.farbe)).ToArray();
            var test = ui.AddComponent<SelbstTest>();
            test.spieler = spieler;
            test.anzeige = anzeige;

            EditorSceneManager.SaveScene(szene, SzenenPfad);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(SzenenPfad, true) };
            AssetDatabase.SaveAssets();
            Debug.Log($"HUSUM-BUILD Szene erzeugt: {daten.teile.Length} Teile, {daten.features.Length} Features");
        }

        static void Figur(Transform eltern, Material kleidung, Material haut)
        {
            GameObject Teil(PrimitiveType typ, string name, Vector3 pos, Vector3 skala, Material m)
            {
                var g = GameObject.CreatePrimitive(typ);
                g.name = name;
                UnityEngine.Object.DestroyImmediate(g.GetComponent<Collider>());
                g.transform.SetParent(eltern, false);
                g.transform.localPosition = pos;
                g.transform.localScale = skala;
                g.GetComponent<Renderer>().sharedMaterial = m;
                g.layer = 2;
                return g;
            }
            Teil(PrimitiveType.Capsule, "Koerper", new Vector3(0f, 0.68f, 0f), new Vector3(0.5f, 0.68f, 0.4f), kleidung);
            Teil(PrimitiveType.Sphere, "Kopf", new Vector3(0f, 1.55f, 0f), new Vector3(0.3f, 0.32f, 0.3f), haut);
            Teil(PrimitiveType.Cube, "Nase", new Vector3(0f, 1.55f, 0.16f), new Vector3(0.06f, 0.06f, 0.08f), haut);
            Teil(PrimitiveType.Cube, "Hut", new Vector3(0f, 1.74f, 0f), new Vector3(0.36f, 0.08f, 0.36f), kleidung);
        }

        static bool Bauen()
        {
            PlayerSettings.productName = "Husum Low-Fi";
            PlayerSettings.companyName = "Husum-Projekt";
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;

            var optionen = new BuildPlayerOptions
            {
                scenes = new[] { SzenenPfad },
                locationPathName = BuildPfad,
                target = BuildTarget.StandaloneOSX,
                options = BuildOptions.None,
            };
            BuildReport bericht = BuildPipeline.BuildPlayer(optionen);
            var s = bericht.summary;
            Debug.Log($"HUSUM-BUILD Ergebnis: {s.result}, {s.totalErrors} Fehler, {s.totalSize / (1024 * 1024)} MB, {s.outputPath}");
            return s.result == BuildResult.Succeeded;
        }
    }
}
