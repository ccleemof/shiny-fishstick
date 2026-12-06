#if UNITY_EDITOR

using UnityEditor;
using UnityEngine;

public static class Mesh2OBJ
{
    [MenuItem("Tools/Mesh2OBJ/Regenerate Lightmap UV2")]
    public static void RegenerateSelected()
    {
        int count = 0;

        foreach (Object obj in Selection.objects)
        {
            Mesh mesh = obj as Mesh;

            if (mesh == null)
                continue;

            Regenerate(mesh);
            count++;
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log(
            $"Mesh2OBJ: regenerated UV2 on {count} mesh(es).");
    }

    public static void Regenerate(Mesh mesh)
    {
        if (mesh == null)
            return;

        Debug.Log(
            $"Mesh2OBJ: generating lightmap UV2 for {mesh.name}...");

        // Only changes the secondary UV set.
        Unwrapping.GenerateSecondaryUVSet(mesh);

        EditorUtility.SetDirty(mesh);

        Debug.Log(
            $"Mesh2OBJ: finished UV2 for {mesh.name}");
    }
}

#endif