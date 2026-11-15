// Datenklassen für die von tools/export_unity.py erzeugte JSON-Datei.
// Feldnamen entsprechen exakt den JSON-Schlüsseln (JsonUtility).
using System;

namespace Husum
{
    [Serializable]
    public class HusumDatei
    {
        public Meta meta;
        public Belegstufe[] belegstufen;
        public Textur[] texturen;
        public FeatureInfo[] features;
        public Landmarke[] landmarken;
        public Gruppe[] gruppen;
        public Teil[] teile;
    }

    [Serializable]
    public class Meta
    {
        public string titel;
        public int stichjahr;
        public string stichjahr_status;
        public string erzeugt_am;
        public string commit;
        public float[] ursprung_epsg25832;
        public string hinweis;
        public string namensnennung;
        public Start start;
    }

    [Serializable]
    public class Start
    {
        public float x;
        public float z;
        public float blick_grad;
    }

    [Serializable]
    public class Belegstufe
    {
        public string id;
        public string bezeichnung;
        public string farbe;
    }

    [Serializable]
    public class Textur
    {
        public string material;
        public string id;
        public float kachel_m;
        public float kachel_y_m;
        public string toenung;
    }

    [Serializable]
    public class FeatureInfo
    {
        public string id;
        public string name;
        public string typ;
        public AttributInfo[] attribute;
    }

    [Serializable]
    public class AttributInfo
    {
        public string name;
        public string belegstufe;
        public string pruefstatus;
        public string autor;
        public string quellen;
        public string text;
    }

    [Serializable]
    public class Landmarke
    {
        public string feature_id;
        public string fbx;
        public float x;
        public float z;
        public float achse_grad;
    }

    [Serializable]
    public class Gruppe
    {
        public string fbx;
    }

    [Serializable]
    public class Teil
    {
        public string feature_id;
        public string teil;
        public string attribut;
        public string belegstufe;
        public string material;
        public bool kollider;
        public float[] vertices;
        public int[] triangles;
    }
}
