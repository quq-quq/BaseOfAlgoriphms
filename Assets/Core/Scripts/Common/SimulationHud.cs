using UnityEngine;

public static class SimulationHud
{
    private static GUIStyle _title;
    private static GUIStyle _data;
    private static GUIStyle _help;

    public static void Draw(string title, string data, string help)
    {
        if (_title == null)
        {
            _title = new GUIStyle(GUI.skin.label) { fontSize = 23, fontStyle = FontStyle.Bold };
            _data = new GUIStyle(GUI.skin.label) { fontSize = 16, wordWrap = true };
            _help = new GUIStyle(_data);
            _title.normal.textColor = Color.white;
            _data.normal.textColor = new Color(.8f, .91f, .97f);
            _help.normal.textColor = new Color(.68f, .83f, .88f);
        }

        Color previousColor = GUI.color;
        Matrix4x4 previousMatrix = GUI.matrix;
        float scale = Mathf.Min(1f, Screen.width / 900f, Screen.height / 550f);
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));

        float width = 460f;
        float dataHeight = _data.CalcHeight(new GUIContent(data), width - 32f);
        float helpHeight = _help.CalcHeight(new GUIContent(help), width - 32f);
        float height = 66f + dataHeight + helpHeight;
        GUI.color = new Color(.04f, .08f, .13f, .92f);
        GUI.DrawTexture(new Rect(16f, 16f, width, height), Texture2D.whiteTexture);
        GUI.color = new Color(.25f, .8f, .84f);
        GUI.DrawTexture(new Rect(16f, 16f, 4f, height), Texture2D.whiteTexture);

        GUI.color = Color.white;
        GUI.Label(new Rect(32f, 24f, width - 32f, 32f), title, _title);
        GUI.Label(new Rect(32f, 60f, width - 32f, dataHeight), data, _data);
        GUI.Label(new Rect(32f, 68f + dataHeight, width - 32f, helpHeight), help, _help);
        GUI.color = previousColor;
        GUI.matrix = previousMatrix;
    }
}
