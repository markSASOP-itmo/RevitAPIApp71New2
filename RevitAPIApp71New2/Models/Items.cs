using Autodesk.Revit.DB;

namespace RevitAPIApp71.Models
{
    /// <summary>Типоразмер основной надписи для списка.</summary>
    public class TitleBlockItem
    {
        public ElementId Id { get; set; }
        public string DisplayName { get; set; }
    }

    /// <summary>Вид для выпадающего списка. Id == null означает «не вставлять вид».</summary>
    public class ViewItem
    {
        public ElementId Id { get; set; }
        public string DisplayName { get; set; }
    }
}
