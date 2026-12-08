using Autodesk.Revit.DB;
using RevitAPIApp71.Models;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows.Input;

namespace RevitAPIApp71.ViewModels
{
    public class MainViewModel : ViewModelBase
    {
        private const int MaxSheets = 500;

        private TitleBlockItem _selectedTitleBlock;
        private ViewItem _selectedView;
        private string _sheetCountText = "1";
        private string _designedBy = string.Empty;

        public ObservableCollection<TitleBlockItem> TitleBlocks { get; }
        public ObservableCollection<ViewItem> Views { get; }

        public ICommand CreateCommand { get; }

        /// <summary>true — пользователь нажал «Создать листы», false — отмена.</summary>
        public event Action<bool> RequestClose;

        public MainViewModel(Document doc)
        {
            TitleBlocks = new ObservableCollection<TitleBlockItem>(LoadTitleBlocks(doc));
            Views = new ObservableCollection<ViewItem>(LoadViews(doc));

            SelectedTitleBlock = TitleBlocks.FirstOrDefault();
            SelectedView = Views.First(); // «— Не вставлять вид —»

            CreateCommand = new RelayCommand(
                _ => RequestClose?.Invoke(true),
                _ => SelectedTitleBlock != null && TryParseCount(out int _));
        }

        public bool HasTitleBlocks => TitleBlocks.Count > 0;

        public TitleBlockItem SelectedTitleBlock
        {
            get => _selectedTitleBlock;
            set => SetField(ref _selectedTitleBlock, value);
        }

        public ViewItem SelectedView
        {
            get => _selectedView;
            set => SetField(ref _selectedView, value);
        }

        public string SheetCountText
        {
            get => _sheetCountText;
            set
            {
                if (SetField(ref _sheetCountText, value))
                    OnPropertyChanged(nameof(CountError));
            }
        }

        public string DesignedBy
        {
            get => _designedBy;
            set => SetField(ref _designedBy, value);
        }

        public int SheetCount
        {
            get
            {
                int n;
                return TryParseCount(out n) ? n : 0;
            }
        }

        /// <summary>Текст ошибки под полем количества (пусто, если значение корректно).</summary>
        public string CountError =>
            TryParseCount(out int _) ? string.Empty : $"Введите целое число от 1 до {MaxSheets}";

        private bool TryParseCount(out int count)
        {
            return int.TryParse(_sheetCountText?.Trim(), out count) && count >= 1 && count <= MaxSheets;
        }

        private static IEnumerable<TitleBlockItem> LoadTitleBlocks(Document doc)
        {
            return new FilteredElementCollector(doc)
                .OfCategory(BuiltInCategory.OST_TitleBlocks)
                .WhereElementIsElementType()
                .Cast<FamilySymbol>()
                .Select(s => new TitleBlockItem
                {
                    Id = s.Id,
                    DisplayName = $"{s.FamilyName} : {s.Name}"
                })
                .OrderBy(i => i.DisplayName, StringComparer.CurrentCultureIgnoreCase)
                .ToList();
        }

        private static IEnumerable<ViewItem> LoadViews(Document doc)
        {
            var allowed = new HashSet<ViewType>
            {
                ViewType.FloorPlan, ViewType.CeilingPlan, ViewType.EngineeringPlan, ViewType.AreaPlan,
                ViewType.Elevation, ViewType.Section, ViewType.Detail, ViewType.ThreeD,
                ViewType.DraftingView, ViewType.Legend
            };

            var items = new List<ViewItem>
            {
                new ViewItem { Id = null, DisplayName = "— Не вставлять вид —" }
            };

            items.AddRange(new FilteredElementCollector(doc)
                .OfClass(typeof(View))
                .Cast<View>()
                .Where(v => !v.IsTemplate && allowed.Contains(v.ViewType))
                .OrderBy(v => v.ViewType.ToString())
                .ThenBy(v => v.Name, StringComparer.CurrentCultureIgnoreCase)
                .Select(v => new ViewItem
                {
                    Id = v.Id,
                    DisplayName = $"{v.Name}  [{v.ViewType}]"
                }));

            return items;
        }
    }
}
