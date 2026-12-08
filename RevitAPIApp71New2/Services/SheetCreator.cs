using Autodesk.Revit.DB;
using System.Collections.Generic;

namespace RevitAPIApp71.Services
{
    public class SheetCreationResult
    {
        public int CreatedCount { get; set; }
        public List<string> Warnings { get; } = new List<string>();
    }

    public static class SheetCreator
    {
        public static SheetCreationResult Create(
            Document doc,
            ElementId titleBlockTypeId,
            int count,
            ElementId viewId,
            string designedBy)
        {
            var result = new SheetCreationResult();

            using (var t = new Transaction(doc, "Создание листов"))
            {
                t.Start();

                // Тип основной надписи может быть не активирован в проекте
                var symbol = doc.GetElement(titleBlockTypeId) as FamilySymbol;
                if (symbol != null && !symbol.IsActive)
                {
                    symbol.Activate();
                    doc.Regenerate();
                }

                View view = viewId != null ? doc.GetElement(viewId) as View : null;
                bool designedByWarned = false;
                bool viewWarned = false;

                for (int i = 0; i < count; i++)
                {
                    ViewSheet sheet = ViewSheet.Create(doc, titleBlockTypeId);

                    // «Designed By» / «Разработал» — через BuiltInParameter, чтобы не зависеть от языка Revit
                    if (!string.IsNullOrWhiteSpace(designedBy))
                    {
                        Parameter p = sheet.get_Parameter(BuiltInParameter.SHEET_DESIGNED_BY);
                        if (p != null && !p.IsReadOnly)
                            p.Set(designedBy.Trim());
                        else if (!designedByWarned)
                        {
                            result.Warnings.Add("Не удалось заполнить параметр «Designed By».");
                            designedByWarned = true;
                        }
                    }

                    if (view != null)
                    {
                        string warning = PlaceView(doc, sheet, view);
                        if (warning != null && !viewWarned)
                        {
                            result.Warnings.Add(warning);
                            viewWarned = true;
                        }
                    }

                    result.CreatedCount++;
                }

                t.Commit();
            }

            return result;
        }

        /// <summary>Возвращает текст предупреждения или null, если вид размещён.</summary>
        private static string PlaceView(Document doc, ViewSheet sheet, View view)
        {
            ElementId toPlace = view.Id;

            // Обычный вид (план, разрез, 3D…) можно разместить только на одном листе,
            // поэтому для каждого следующего листа делаем копию вида.
            // Легенды допускают размещение на нескольких листах — копия не нужна.
            if (!Viewport.CanAddViewToSheet(doc, sheet.Id, toPlace))
            {
                if (view.CanViewBeDuplicated(ViewDuplicateOption.WithDetailing))
                    toPlace = view.Duplicate(ViewDuplicateOption.WithDetailing);
                else if (view.CanViewBeDuplicated(ViewDuplicateOption.Duplicate))
                    toPlace = view.Duplicate(ViewDuplicateOption.Duplicate);
                else
                    return $"Вид «{view.Name}» нельзя продублировать — он вставлен не на все листы.";

                if (!Viewport.CanAddViewToSheet(doc, sheet.Id, toPlace))
                    return $"Вид «{view.Name}» нельзя разместить на листе.";
            }

            doc.Regenerate(); // чтобы Outline листа учитывал рамку основной надписи

            BoundingBoxUV o = sheet.Outline;
            var center = new XYZ((o.Min.U + o.Max.U) / 2.0, (o.Min.V + o.Max.V) / 2.0, 0);

            Viewport.Create(doc, sheet.Id, toPlace, center);
            return null;
        }
    }
}
