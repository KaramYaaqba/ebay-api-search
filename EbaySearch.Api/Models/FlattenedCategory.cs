public class FlattenedCategory
{
    public string CategoryId { get; set; }
    public string CategoryName { get; set; }
    public int Level { get; set; }

    public static List<FlattenedCategory> FlattenCategories(CategoryTreeNode node, int level = 0)
    {
        var list = new List<FlattenedCategory>();
        if (node.Category != null)
        {
            list.Add(new FlattenedCategory
            {
                CategoryId = node.Category.CategoryId,
                // Add indentation (using dashes or spaces) based on the level
                CategoryName = new string('-', level * 2) + node.Category.CategoryName,
                Level = level
            });
        }
        if (node.ChildCategoryTreeNodes != null)
        {
            foreach (var child in node.ChildCategoryTreeNodes)
            {
                list.AddRange(FlattenCategories(child, level + 1));
            }
        }
        return list;
    }
}