using System.Reflection;
using SkullStorage.Core;
using Sons.Crafting;
using Sons.Weapon;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SkullStorage;

internal static class StorageBookArt
{
    private const string Resource = "SkullStorage.Assets.BookArtwokPage.png";
    private static Texture2D? _image;

    // The complete uploaded page already contains both drawings and costs.
    // Load its pixels unchanged; no native texture copies or extra cost labels.
    internal static void Request(BlueprintBookPageData page)
    {
        if (_image == null || !_image) _image = Create();
        page._pageImage = _image;
    }

    internal static void Refresh(BlueprintBookController book)
    {
        var pages = book._pages?._pages;
        var index = book._currentPageIndex;
        if (pages == null || index < 0 || index >= pages.Count) return;
        var page = pages[index];
        if (page?._topRecipe?.Id != StorageRules.RecipeId ||
            page?._bottomRecipe?.Id != SmallRockRules.RecipeId) return;
        Request(page);
        var material = book._pageMaterial;
        if (material == null || !material || !material.HasProperty("_BaseColorMap")) return;
        var shown = material.GetTexture("_BaseColorMap");
        if (shown == null || !shown || shown.Pointer != _image!.Pointer)
            BlueprintBookController.SetBaseColorMapTexture(material, _image, pages);
    }

    private static Texture2D Create()
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(Resource)
            ?? throw new InvalidOperationException("The uploaded storage book artwork is missing from the mod.");
        using var bytes = new MemoryStream();
        stream.CopyTo(bytes);
        Texture2D? image = null;
        try
        {
            image = new Texture2D(2, 2, TextureFormat.RGBA32, true) {
                name = "SkullStorage_BookPage", hideFlags = HideFlags.DontUnloadUnusedAsset,
                ignoreMipmapLimit = true, filterMode = FilterMode.Trilinear, anisoLevel = 8,
                mipMapBias = 0f, wrapMode = TextureWrapMode.Clamp
            };
            if (!ImageConversion.LoadImage(image, bytes.ToArray(), false) || image.width != 1024 || image.height != 1024)
                throw new InvalidOperationException("The embedded storage page is not a readable 1024x1024 PNG.");
            image.Apply(true, true);
            Mod.Info("BOOK ART: loaded the supplied 1024x1024 skull/small-rock page unchanged; native recipe slots and captions retained.");
            return image;
        }
        catch
        {
            if (image != null) Object.Destroy(image);
            throw;
        }
    }
}
