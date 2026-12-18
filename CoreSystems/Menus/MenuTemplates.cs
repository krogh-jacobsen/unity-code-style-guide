using UnityEngine.UIElements;

namespace UnityStarter.CoreSystems
{
    /// <summary>Clones panel templates into a menu's panel host.</summary>
    public static class MenuTemplates
    {
        /// <summary>Clones <paramref name="asset"/> into <paramref name="content"/> and returns the clone, or adds a
        /// "missing template" label and returns <paramref name="content"/> when unassigned.</summary>
        public static VisualElement Clone(VisualTreeAsset asset, VisualElement content)
        {
            if (asset == null)
            {
                content.Add(new Label("Missing panel template."));
                return content;
            }

            TemplateContainer tree = asset.CloneTree();
            tree.AddToClassList("panel-content");
            content.Add(tree);
            return tree;
        }
    }
}
