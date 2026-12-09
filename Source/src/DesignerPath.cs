using UnityEngine;

namespace SkullStorage;
internal static class DesignerPath
{
    internal static string Of(Transform root,Transform t)
    {
        var parts=new List<string>();
        while(t!=null&&t.Pointer!=root.Pointer&&parts.Count<64){parts.Add(t.GetSiblingIndex().ToString("D3")+":"+t.name);t=t.parent;}
        if(t==null)throw new InvalidOperationException("Frame piece is outside holder.");parts.Reverse();return string.Join("/",parts);
    }
    internal static bool Owned(Transform t)
    {for(var n=0;n<64&&t!=null;n++,t=t.parent)if(t.name.StartsWith("SmallRockDesigner_",StringComparison.Ordinal))return true;return false;}
}
