using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>Assets/Sprites/FOOD 에 들어온 요리 그림을 파일 이름으로 찾아 DishRecipes 목록에 연결한다.</summary>
public class DishImageSync : AssetPostprocessor
{
    private const string Folder = "Assets/Sprites/FOOD";

    [InitializeOnLoadMethod]
    private static void SyncOnLoad()
    {
        Schedule();
    }

    // 처음 들어온 그림은 UI에서 쓸 수 있게 스프라이트로 가져온다.
    private void OnPreprocessTexture()
    {
        TextureImporter importer = (TextureImporter)assetImporter;

        if (!IsDishImage(assetPath) || !importer.importSettingsMissing)
            return;

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
    }

    private static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
    {
        if (imported.Concat(moved).Any(IsDishImage))
            Schedule();
    }

    private static bool IsDishImage(string path)
    {
        return path.StartsWith(Folder + "/DISH_");
    }

    private static void Schedule()
    {
        EditorApplication.delayCall -= Sync;
        EditorApplication.delayCall += Sync;
    }

    public static void Sync()
    {
        DishRecipes list = DishRecipes.Load();

        if (list == null)
            return;

        string[] paths = AssetDatabase.FindAssets("t:Sprite", new[] { Folder })
            .Select(AssetDatabase.GUIDToAssetPath)
            .ToArray();

        bool changed = false;

        foreach (DishRecipes.Recipe recipe in list.Recipes)
        {
            string path = paths.FirstOrDefault(entry => Path.GetFileNameWithoutExtension(entry) == recipe.ImageName);

            if (path == null)
                continue;

            Sprite image = AssetDatabase.LoadAssetAtPath<Sprite>(path);

            if (recipe.image == image)
                continue;

            recipe.image = image;
            changed = true;
        }

        if (!changed)
            return;

        EditorUtility.SetDirty(list);
        AssetDatabase.SaveAssetIfDirty(list);
    }
}
