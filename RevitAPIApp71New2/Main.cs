using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using RevitAPIApp71.Services;
using RevitAPIApp71.ViewModels;
using RevitAPIApp71.Views;
using System;
using System.Text;
using System.Windows.Interop;

namespace RevitAPIApp71
{
    [Transaction(TransactionMode.Manual)]
    public class Main : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            try
            {
                UIApplication uiapp = commandData.Application;
                UIDocument uidoc = uiapp.ActiveUIDocument;
                Document doc = uidoc.Document;

                var viewModel = new MainViewModel(doc);

                if (!viewModel.HasTitleBlocks)
                {
                    TaskDialog.Show("Создание листов",
                        "В проекте не загружено ни одного типоразмера семейства «Основные надписи».");
                    return Result.Cancelled;
                }

                var window = new MainWindow(viewModel);
                new WindowInteropHelper(window) { Owner = uiapp.MainWindowHandle };

                if (window.ShowDialog() != true)
                    return Result.Cancelled;

                SheetCreationResult result = SheetCreator.Create(
                    doc,
                    viewModel.SelectedTitleBlock.Id,
                    viewModel.SheetCount,
                    viewModel.SelectedView?.Id,
                    viewModel.DesignedBy);

                var sb = new StringBuilder();
                sb.AppendLine($"Создано листов: {result.CreatedCount}");
                if (result.Warnings.Count > 0)
                {
                    sb.AppendLine();
                    sb.AppendLine("Предупреждения:");
                    foreach (string w in result.Warnings)
                        sb.AppendLine("• " + w);
                }
                TaskDialog.Show("Создание листов", sb.ToString());

                return Result.Succeeded;
            }
            catch (Autodesk.Revit.Exceptions.OperationCanceledException)
            {
                return Result.Cancelled;
            }
            catch (Exception ex)
            {
                message = ex.Message;
                return Result.Failed;
            }
        }
    }
}