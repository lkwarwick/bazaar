using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Bazaar
{
    /// <summary>
    /// A ListView that lays out a flat item source in rows with a configurable number of columns.
    /// </summary>
    [UxmlElement]
    public partial class GridListView : ListView
    {
        private readonly List<int> _rowIndices = new();
        private IList _gridItemsSource;
        private int _itemsPerRow = 3;

        /// <summary>
        /// Gets or sets the number of item cells displayed in each row.
        /// </summary>
        [UxmlAttribute]
        public int itemsPerRow
        {
            get => _itemsPerRow;
            set
            {
                if (value <= 0)
                    throw new ArgumentOutOfRangeException(nameof(value), "Items per row must be greater than zero.");

                if (_itemsPerRow == value)
                    return;

                _itemsPerRow = value;
                RebuildGrid();
                base.Rebuild();
            }
        }

        /// <summary>
        /// Gets or sets the flat list of items displayed by this grid.
        /// </summary>
        public new IList itemsSource
        {
            get => _gridItemsSource;
            set
            {
                _gridItemsSource = value;
                RebuildGrid();
                base.Rebuild();
            }
        }

        /// <summary>
        /// Creates one cell when no item template is assigned.
        /// </summary>
        public Func<VisualElement> makeCell { get; set; }

        /// <summary>
        /// Binds an item from the flat source to its cell using the item's source index.
        /// </summary>
        public Action<VisualElement, int> bindCell { get; set; }

        /// <summary>
        /// Unbinds an item from its cell using the item's source index.
        /// </summary>
        public Action<VisualElement, int> unbindCell { get; set; }

        public GridListView()
        {
            base.makeItem = MakeRow;
            base.bindItem = BindRow;
            base.unbindItem = UnbindRow;
            base.virtualizationMethod = CollectionVirtualizationMethod.FixedHeight;
            base.selectionType = SelectionType.None;
            base.itemsSource = _rowIndices;
        }

        /// <summary>
        /// Refreshes the grid after the source list's contents have changed.
        /// </summary>
        public new void RefreshItems()
        {
            RebuildGrid();
            base.RefreshItems();
        }

        /// <summary>
        /// Rebuilds the grid after its cell template or layout has changed.
        /// </summary>
        public new void Rebuild()
        {
            RebuildGrid();
            base.Rebuild();
        }

        private VisualElement MakeRow()
        {
            var row = new VisualElement();
            row.style.flexDirection = FlexDirection.Row;
            row.style.justifyContent = Justify.Center;

            for (int column = 0; column < _itemsPerRow; column++)
            {
                VisualElement cell = makeCell != null
                    ? makeCell()
                    : itemTemplate?.Instantiate();

                if (cell == null)
                    throw new InvalidOperationException("GridListView requires an item template or makeCell callback.");

                cell.style.flexGrow = 1;
                cell.style.flexShrink = 1;
                cell.style.flexBasis = 0;
                row.Add(cell);
            }

            return row;
        }

        private void BindRow(VisualElement row, int rowIndex)
        {
            RemoveRowBackground(row);

            for (int column = 0; column < _itemsPerRow; column++)
            {
                VisualElement cell = row[column];
                int itemIndex = rowIndex * _itemsPerRow + column;
                bool hasItem = _gridItemsSource != null && itemIndex < _gridItemsSource.Count;
                cell.style.visibility = hasItem ? Visibility.Visible : Visibility.Hidden;

                if (hasItem)
                    bindCell?.Invoke(cell, itemIndex);
            }
        }

        private void UnbindRow(VisualElement row, int rowIndex)
        {
            if (unbindCell == null)
                return;

            for (int column = 0; column < row.childCount; column++)
            {
                VisualElement cell = row[column];
                if (cell.resolvedStyle.visibility != Visibility.Visible)
                    continue;

                unbindCell(cell, rowIndex * _itemsPerRow + column);
            }
        }

        private void RebuildGrid()
        {
            base.makeItem = MakeRow;
            base.bindItem = BindRow;
            base.unbindItem = UnbindRow;

            _rowIndices.Clear();

            int itemCount = _gridItemsSource?.Count ?? 0;
            int rowCount = itemCount / _itemsPerRow;
            if (itemCount % _itemsPerRow != 0)
                rowCount++;

            for (int row = 0; row < rowCount; row++)
                _rowIndices.Add(row);
        }

        private static void RemoveRowBackground(VisualElement element)
        {
            VisualElement row = element;
            while (row != null && !row.ClassListContains("unity-collection-view__item"))
                row = row.parent;

            if (row != null)
                row.style.backgroundColor = Color.clear;
        }
    }
}
