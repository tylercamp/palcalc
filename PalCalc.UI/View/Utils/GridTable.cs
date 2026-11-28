using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Markup;

namespace PalCalc.UI.View.Utils
{
    /// <summary>
    /// Lays out rows in shared columns. Each row fills the content columns in order.
    /// Collapsed cells keep their slots. Collapsed rows take up no space.
    /// </summary>
    /// 
    /// <remarks>
    ///     <see cref="ItemsSource"/> appends rows after the declared rows.
    ///     <see cref="ItemTemplate"/> must produce a <see cref="GridRow"/> bound to the item.
    ///     "Reserved" columns are ignored when the control decides which columns to place content in.
    ///     A column is reserved if either CellTemplate or SpanningTemplate are specified, or <c>AcceptsRowContent="False"</c>.
    ///     <see cref="GridTableColumn.CellTemplate"/> renders per row with the row's data context.
    ///     <see cref="GridTableColumn.SpanningTemplate"/> renders across the table with the table's data context.
    ///     Column spacing inserts gaps between adjacent content columns and sets the minimum width of auto-sized reserved columns.
    /// </remarks>
    /// 
    /// <example>
    /// <code><![CDATA[
    /// <!-- Simple table with spacing -->
    /// <vu:GridTable RowSpacing="4" ColumnSpacing="8">
    ///     <vu:GridTable.Columns>
    ///         <vu:GridTableColumn Width="Auto" />
    ///         <vu:GridTableColumn Width="*" />
    ///     </vu:GridTable.Columns>
    ///     <vu:GridRow>
    ///         <TextBlock Text="World" />
    ///         <TextBlock Text="{Binding WorldName}" />
    ///     </vu:GridRow>
    /// </vu:GridTable>
    /// ]]></code>
    /// </example>
    /// 
    /// <example>
    /// <code><![CDATA[
    /// <!-- Column with CellTemplate, instantiated for each row, does not host row content -->
    /// <vu:GridTableColumn>
    ///     <vu:GridTableColumn.CellTemplate>
    ///         <DataTemplate>
    ///             ...
    ///         </DataTemplate>
    ///     </vu:GridTableColumn.CellTemplate>
    /// </vu:GridTableColumn>
    /// ]]></code>
    /// </example>
    /// 
    /// <example>
    /// <code><![CDATA[
    /// <!-- Normal column which hosts content, implicit styles in <Resources> are only applied to cells of that column -->
    /// <vu:GridTableColumn>
    ///     <vu:GridTableColumn.Resources>
    ///         <Style TargetType="Label>
    ///             ...
    ///         </Style>
    ///     </vu:GridTableColumn.Resources>
    /// </vu:GridTableColumn>
    /// ]]></code>
    /// </example>
    [ContentProperty(nameof(Rows))]
    public sealed class GridTable : Grid
    {
        public static readonly DependencyProperty RowSpacingProperty = RegisterSpacing(nameof(RowSpacing));
        public static readonly DependencyProperty ColumnSpacingProperty = RegisterSpacing(nameof(ColumnSpacing));
        public static readonly DependencyProperty ItemsSourceProperty = DependencyProperty.Register(
            nameof(ItemsSource), typeof(IEnumerable), typeof(GridTable),
            new PropertyMetadata(null, OnItemsSourceChanged));
        public static readonly DependencyProperty ItemTemplateProperty = DependencyProperty.Register(
            nameof(ItemTemplate), typeof(DataTemplate), typeof(GridTable),
            new PropertyMetadata(null, (table, _) => ((GridTable)table).InvalidateItemRows()));

        private readonly HashSet<GridRow> observedRows = [];
        private readonly HashSet<GridTableColumn> observedColumns = [];
        private readonly List<Border> cellHosts = [];
        private List<GridRow> itemRows = [];
        private bool needsItemRows = true;
        private bool needsRebuild = true;

        public GridTable()
        {
            Rows.CollectionChanged += (_, _) => InvalidateTable();
            Columns.CollectionChanged += (_, _) => InvalidateTable();
        }

        public ObservableCollection<GridRow> Rows { get; } = [];
        public ObservableCollection<GridTableColumn> Columns { get; } = [];

        public IEnumerable ItemsSource
        {
            get => (IEnumerable)GetValue(ItemsSourceProperty);
            set => SetValue(ItemsSourceProperty, value);
        }

        public DataTemplate ItemTemplate
        {
            get => (DataTemplate)GetValue(ItemTemplateProperty);
            set => SetValue(ItemTemplateProperty, value);
        }

        private static void OnItemsSourceChanged(DependencyObject target, DependencyPropertyChangedEventArgs args)
        {
            var table = (GridTable)target;
            if (args.OldValue is INotifyCollectionChanged oldSource)
                CollectionChangedEventManager.RemoveHandler(oldSource, table.OnItemsChanged);
            if (args.NewValue is INotifyCollectionChanged newSource)
                CollectionChangedEventManager.AddHandler(newSource, table.OnItemsChanged);
            table.InvalidateItemRows();
        }

        private void OnItemsChanged(object sender, NotifyCollectionChangedEventArgs args) => InvalidateItemRows();

        private void InvalidateItemRows()
        {
            needsItemRows = true;
            InvalidateTable();
        }

        private List<GridRow> CreateItemRows()
        {
            if (ItemsSource == null) return [];

            var rows = new List<GridRow>();
            foreach (var item in ItemsSource)
            {
                if (ItemTemplate?.LoadContent() is not GridRow row)
                    throw new InvalidOperationException("GridTable.ItemTemplate must produce a GridRow.");

                row.DataContext = item;
                rows.Add(row);
            }
            return rows;
        }

        public double RowSpacing
        {
            get => (double)GetValue(RowSpacingProperty);
            set => SetValue(RowSpacingProperty, value);
        }

        public double ColumnSpacing
        {
            get => (double)GetValue(ColumnSpacingProperty);
            set => SetValue(ColumnSpacingProperty, value);
        }

        private static DependencyProperty RegisterSpacing(string name) =>
            DependencyProperty.Register(
                name, typeof(double), typeof(GridTable),
                new PropertyMetadata(0d, (table, _) => ((GridTable)table).InvalidateTable()),
                value => value is double spacing && double.IsFinite(spacing) && spacing >= 0
            );

        private void InvalidateTable()
        {
            needsRebuild = true;
            InvalidateMeasure();
        }

        protected override Size MeasureOverride(Size constraint)
        {
            if (needsRebuild)
            {
                needsRebuild = false;
                Rebuild();
            }

            return base.MeasureOverride(constraint);
        }

        private void Rebuild()
        {
            if (needsItemRows)
            {
                needsItemRows = false;
                itemRows = CreateItemRows();
            }

            var rows = Rows.Concat(itemRows).ToList();
            var tracks = BuildTracks();
            var contentTracks = tracks.Where(track => track.Column?.AllowsRowContent == true).ToList();
            foreach (var row in rows)
            {
                if (row.Cells.Count > contentTracks.Count)
                    throw new InvalidOperationException("A GridRow has more cells than the GridTable has content columns.");
            }

            foreach (var row in observedRows) row.LayoutChanged -= InvalidateTable;
            foreach (var column in observedColumns) column.LayoutChanged -= InvalidateTable;
            observedRows.Clear();
            observedColumns.Clear();

            foreach (var row in rows.Distinct())
            {
                observedRows.Add(row);
                row.LayoutChanged += InvalidateTable;
            }
            foreach (var column in Columns.Distinct())
            {
                observedColumns.Add(column);
                column.LayoutChanged += InvalidateTable;
            }

            foreach (var host in cellHosts) host.Child = null;
            cellHosts.Clear();
            Children.Clear();
            RowDefinitions.Clear();
            ColumnDefinitions.Clear();

            foreach (var track in tracks)
                ColumnDefinitions.Add(track.Definition);

            foreach (var row in rows)
            {
                // The row itself stays in the tree so its bindings work even while it's collapsed.
                Children.Add(row);
                if (row.Visibility == Visibility.Collapsed) continue;

                if (RowDefinitions.Count > 0 && RowSpacing > 0)
                    RowDefinitions.Add(new RowDefinition { Height = new GridLength(RowSpacing) });

                var rowIndex = RowDefinitions.Count;
                RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                SetRow(row, rowIndex);

                for (var index = 0; index < row.Cells.Count; index++)
                {
                    var track = contentTracks[index];
                    var host = new Border { Resources = GetCellResources(track.Column, row), Child = row.Cells[index] };
                    host.SetBinding(DataContextProperty, new Binding(nameof(DataContext)) { Source = row });
                    host.SetBinding(VisibilityProperty, new Binding(nameof(Visibility)) { Source = row });
                    cellHosts.Add(host);
                    AddCell(host, rowIndex, track.Index);
                }

                foreach (var track in tracks)
                {
                    if (track.Column?.CellTemplate is { } template)
                    {
                        var cell = CreateTemplateCell(template, row);
                        cell.Resources = GetCellResources(track.Column, row);
                        cell.SetBinding(VisibilityProperty, new Binding(nameof(Visibility)) { Source = row });
                        AddCell(cell, rowIndex, track.Index);
                    }
                }
            }

            if (RowDefinitions.Count == 0) return;
            foreach (var track in tracks)
            {
                if (track.Column?.SpanningTemplate is { } template)
                {
                    var cell = CreateTemplateCell(template, this);
                    cell.Resources = track.Column.Resources;
                    SetRowSpan(cell, RowDefinitions.Count);
                    AddCell(cell, 0, track.Index);
                }
            }
        }

        private List<(GridTableColumn Column, ColumnDefinition Definition, int Index)> BuildTracks()
        {
            var tracks = new List<(GridTableColumn, ColumnDefinition, int)>();
            var previousAcceptsContent = false;

            foreach (var column in Columns)
            {
                var hasTemplate = column.CellTemplate != null || column.SpanningTemplate != null;
                if (column.CellTemplate != null && column.SpanningTemplate != null)
                    throw new InvalidOperationException("A GridTableColumn can only specify one template.");
                if (hasTemplate && column.AcceptsRowContent == true)
                    throw new InvalidOperationException("A templated GridTableColumn cannot accept row content.");

                var acceptsContent = column.AllowsRowContent;
                if (acceptsContent && previousAcceptsContent && ColumnSpacing > 0)
                    tracks.Add((null, new ColumnDefinition { Width = new GridLength(ColumnSpacing) }, tracks.Count));

                // Explicit fixed spacers set their own gap. Auto-sized spacers can grow beyond the default gap.
                var width = !acceptsContent
                    && DependencyPropertyHelper.GetValueSource(column, GridTableColumn.WidthProperty).BaseValueSource == BaseValueSource.Default
                    ? GridLength.Auto
                    : column.Width;
                var minWidth = !acceptsContent && width.IsAuto ? Math.Max(column.MinWidth, ColumnSpacing) : column.MinWidth;
                tracks.Add((column, new ColumnDefinition
                {
                    Width = width,
                    MinWidth = minWidth,
                    MaxWidth = Math.Max(minWidth, column.MaxWidth),
                    SharedSizeGroup = column.SharedSizeGroup,
                }, tracks.Count));

                previousAcceptsContent = acceptsContent;
            }

            return tracks;
        }

        private static ResourceDictionary GetCellResources(GridTableColumn column, GridRow row)
        {
            // The cell hosts are siblings of the row, so include its resources explicitly.
            // WPF searches merged dictionaries in reverse order, giving the row precedence.
            return new ResourceDictionary
            {
                MergedDictionaries = { column.Resources, row.Resources },
            };
        }

        private static ContentPresenter CreateTemplateCell(DataTemplate template, FrameworkElement context)
        {
            var cell = new ContentPresenter { ContentTemplate = template };
            cell.SetBinding(ContentPresenter.ContentProperty, new Binding(nameof(DataContext)) { Source = context });
            return cell;
        }

        private void AddCell(UIElement cell, int row, int column)
        {
            SetRow(cell, row);
            SetColumn(cell, column);
            Children.Add(cell);
        }
    }

    [ContentProperty(nameof(Cells))]
    public sealed class GridRow : FrameworkElement
    {
        public GridRow()
        {
            Cells.CollectionChanged += (_, _) => LayoutChanged?.Invoke();
            IsHitTestVisible = false;
        }

        public ObservableCollection<UIElement> Cells { get; } = [];

        internal event Action LayoutChanged;

        protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
        {
            base.OnPropertyChanged(e);
            if (
                e.Property == VisibilityProperty &&
                ((Visibility)e.OldValue == Visibility.Collapsed || (Visibility)e.NewValue == Visibility.Collapsed)
            ) LayoutChanged?.Invoke();
        }
    }

    public sealed class GridTableColumn : ColumnDefinition
    {
        public static readonly DependencyProperty AcceptsRowContentProperty = Register(nameof(AcceptsRowContent), typeof(bool?));
        public static readonly DependencyProperty CellTemplateProperty = Register(nameof(CellTemplate), typeof(DataTemplate));
        public static readonly DependencyProperty SpanningTemplateProperty = Register(nameof(SpanningTemplate), typeof(DataTemplate));

        public bool? AcceptsRowContent
        {
            get => (bool?)GetValue(AcceptsRowContentProperty);
            set => SetValue(AcceptsRowContentProperty, value);
        }

        public DataTemplate CellTemplate
        {
            get => (DataTemplate)GetValue(CellTemplateProperty);
            set => SetValue(CellTemplateProperty, value);
        }

        public DataTemplate SpanningTemplate
        {
            get => (DataTemplate)GetValue(SpanningTemplateProperty);
            set => SetValue(SpanningTemplateProperty, value);
        }

        internal bool AllowsRowContent => AcceptsRowContent ?? (CellTemplate == null && SpanningTemplate == null);
        internal event Action LayoutChanged;

        private static DependencyProperty Register(string name, Type type) =>
            DependencyProperty.Register(
                name, type, typeof(GridTableColumn),
                new PropertyMetadata(null, (column, _) => ((GridTableColumn)column).LayoutChanged?.Invoke())
            );

        protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
        {
            base.OnPropertyChanged(e);
            if (
                e.Property == WidthProperty ||
                e.Property == MinWidthProperty ||
                e.Property == MaxWidthProperty ||
                e.Property == SharedSizeGroupProperty
            ) LayoutChanged?.Invoke();
        }
    }
}
