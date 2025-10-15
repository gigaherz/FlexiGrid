using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.UI;
using static Gigaherz.FlexiGrid.FlexiGridLayoutGroup;

namespace Gigaherz.FlexiGrid
{
    public class FlexiGridLayoutGroup : LayoutGroup
    {
        [SerializeField]
        protected Vector2 m_Spacing = Vector2.zero;

        /// <summary>
        /// The spacing to use between layout elements in the grid on both axes.
        /// </summary>
        public Vector2 spacing
        {
            get => m_Spacing;
            set => SetProperty(ref m_Spacing, value);
        }

        [SerializeField]
        protected ColumnDefinition[] m_Columns = new ColumnDefinition[1];

        /// <summary>
        /// The columns to use in the grid layout.
        /// </summary>
        public ColumnDefinition[] columns
        {
            get => m_Columns;
            set => SetProperty1(ref m_Columns, value);
        }

        [SerializeField]
        protected RowDefinition[] m_Rows = new RowDefinition[1];

        /// <summary>
        /// The rows to use in the grid layout
        /// </summary>
        public RowDefinition[] rows
        {
            get => m_Rows;
            set => SetProperty1(ref m_Rows, value);
        }

        [SerializeField]
        private NamedArea[] m_Areas;

        /// <summary>
        /// Names for cells or groups of cells.
        /// </summary>
        public NamedArea[] areas
        {
            get => m_Areas;
            set => SetProperty1(ref m_Areas, value);
        }

        private List<FlexiGridFitter> m_GridChildren = new();
        protected List<FlexiGridFitter> gridChildren => m_GridChildren;


        private Dictionary<string, NamedArea> m_AreasByName = new();

        /// <summary>
        /// Called by the layout system to calculate the horizontal layout size.
        /// Also see ILayoutElement
        /// </summary>
        public override void CalculateLayoutInputHorizontal()
        {
            base.CalculateLayoutInputHorizontal();

            gridChildren.Clear();
            foreach (var child in rectChildren)
            {
                if (child.TryGetComponent<FlexiGridFitter>(out var fitter))
                {
                    gridChildren.Add(fitter);

                    UpdateChildArea(fitter);
                }
            }

            if (areas != null)
            {
                foreach (var area in areas)
                {
                    m_AreasByName[area.name] = area;
                }
            }

            for (int i = 0; i < m_Columns.Length; i++)
            {
                var column = m_Columns[i];
                column.innerWidth = 0;
            }

            // calculate inner width of each column (the minimum width as defined by the contents)
            foreach (var child in gridChildren)
            {
                Area area = child.area;

                if (area.columnStart == area.columnEnd)
                {
                    var col = m_Columns[Math.Clamp(area.columnStart,0, m_Columns.Length-1)];
                    if (col.autoSize)
                    {
                        col.innerWidth = child.rectTransform.sizeDelta.x;
                    }
                }
            }

            // calculate right position of each column (expands minimum width to account for )
            foreach (var child in gridChildren)
            {
                Area area = child.area;
                if (area.columnStart < area.columnEnd)
                {
                    var widthRemaining = child.rectTransform.sizeDelta.x;
                    var endCol = Math.Clamp(area.columnEnd, 0, m_Columns.Length - 1);
                    var col = m_Columns[endCol];
                    if (col.autoSize)
                    {
                        for (int i = Math.Max(0, area.columnStart); i < endCol; i++)
                        {
                            var col0 = m_Columns[i];
                            widthRemaining -= col0.width;
                        }
                        col.innerWidth = Math.Max(col.innerWidth, widthRemaining);
                    }
                }
            }

            // calculate the total weight of the proportionals
            var outerSize = this.rectTransform.sizeDelta.x;
            var proportionalSize = outerSize - padding.left - padding.right - (m_Columns.Length-1) * spacing.x;
            float proportionalAcc = 0;
            for (int i = 0; i < m_Columns.Length; i++)
            {
                var column = m_Columns[i];
                switch (column.sizeMode)
                {
                    case SizeMode.Auto:
                        proportionalSize -= column.innerWidth;
                        break;
                    case SizeMode.Fixed:
                        proportionalSize -= column.width;
                        break;
                    case SizeMode.Proportional:
                        proportionalAcc += column.width;
                        break;
                }
            }

            // calculate the final width based on auto/proportional
            float prevRight = padding.left;
            for (int i = 0; i < m_Columns.Length; i++)
            {
                var column = m_Columns[i];
                column.actualWidth = column.sizeMode switch
                {
                    SizeMode.Auto => column.innerWidth,
                    SizeMode.Proportional => proportionalSize * column.width / proportionalAcc,
                    _ => column.width,
                };
                column.leftEdge = prevRight + ((i > 0) ? spacing.x : 0);
                prevRight = column.rightEdge = column.leftEdge + column.actualWidth;
            }
        }

        /// <summary>
        /// Called by the layout system to calculate the vertical layout size.
        /// Also see ILayoutElement
        /// </summary>
        public override void CalculateLayoutInputVertical()
        {
            for (int i = 0; i < m_Rows.Length; i++)
            {
                var column = m_Rows[i];
                column.innerHeight = 0;
            }

            // calculate inner width of each column (the minimum width as defined by the contents)
            foreach (var child in gridChildren)
            {
                Area area = child.area;

                if (area.rowStart == area.rowEnd)
                {
                    var row = m_Rows[Math.Clamp(area.rowStart, 0, m_Rows.Length - 1)];
                    if (row.autoSize)
                    {
                        row.innerHeight = child.rectTransform.sizeDelta.y;
                    }
                }
            }

            // calculate right position of each column (expands minimum width to account for )
            foreach (var child in gridChildren)
            {
                Area area = child.area;
                if (area.rowStart < area.rowEnd)
                {
                    var heightRemaining = child.rectTransform.sizeDelta.y;
                    var endRow = Math.Clamp(area.rowEnd, 0, m_Rows.Length - 1);
                    var row = m_Rows[endRow];
                    if (row.autoSize)
                    {
                        for (int i = Math.Max(0, area.columnStart); i < endRow; i++)
                        {
                            var col0 = m_Columns[i];
                            heightRemaining -= col0.width;
                        }
                        row.innerHeight = Math.Max(row.innerHeight, heightRemaining);
                    }
                }
            }

            // calculate the total weight of the proportionals
            var outerSize = this.rectTransform.sizeDelta.y;
            var proportionalSize = outerSize - padding.top - padding.bottom - (m_Rows.Length - 1) * spacing.y;
            float proportionalAcc = 0;
            for (int i = 0; i < m_Rows.Length; i++)
            {
                var row = m_Rows[i];
                switch (row.sizeMode)
                {
                    case SizeMode.Auto:
                        proportionalSize -= row.innerHeight;
                        break;
                    case SizeMode.Fixed:
                        proportionalSize -= row.height;
                        break;
                    case SizeMode.Proportional:
                        proportionalAcc += row.height;
                        break;
                }
            }

            // calculate the final width based on auto/proportional
            float prevRight = padding.top;
            for (int i = 0; i < m_Rows.Length; i++)
            {
                var row = m_Rows[i];
                row.actualHeight = row.sizeMode switch
                {
                    SizeMode.Auto => row.innerHeight,
                    SizeMode.Proportional => proportionalSize * row.height / proportionalAcc,
                    _ => row.height,
                };
                row.topEdge = prevRight + ((i > 0) ? spacing.y : 0);
                prevRight = row.bottomEdge = row.topEdge + row.actualHeight;
            }
        }

        private void UpdateChildArea(FlexiGridFitter child)
        {
            if (!string.IsNullOrEmpty(child.areaName) && m_AreasByName.TryGetValue(child.areaName, out var _a))
                child.area = _a.area;
        }

        /// <summary>
        /// Called by the layout system
        /// Also see ILayoutElement
        /// </summary>
        public override void SetLayoutHorizontal()
        {
            // calculate inner width of each column (the minimum width as defined by the contents)
            foreach (var child in gridChildren)
            {
                Area area = child.area;

                var colStart = Math.Clamp(area.columnStart, 0, Math.Min(area.columnEnd, m_Columns.Length - 1));
                var colEnd = Math.Clamp(area.columnEnd, colStart, m_Columns.Length - 1);
                var columnStart = m_Columns[colStart];
                var columnEnd = m_Columns[colEnd];
                var rect = child.rectTransform;

                m_Tracker.Add(this, rect,
                    DrivenTransformProperties.AnchorMinX |
                    DrivenTransformProperties.AnchorMaxY |
                    DrivenTransformProperties.AnchoredPositionX |
                    DrivenTransformProperties.SizeDeltaX |
                    DrivenTransformProperties.PivotX);

                rect.anchorMin = new Vector2(0, rect.anchorMin.y);
                rect.anchorMin = new Vector2(0, rect.anchorMin.y);
                rect.sizeDelta = new Vector2(columnEnd.rightEdge - columnStart.leftEdge, rect.sizeDelta.y);
                rect.pivot = new Vector2(0, rect.pivot.y);
                rect.anchoredPosition = new Vector2(columnStart.leftEdge, rect.anchoredPosition.y);

                //Debug.Log("FlexiGrid - resized object " + rect.name + " x=(" + columnStart.leftEdge + " .. " + columnEnd.rightEdge + ")", this);
            }
        }

        /// <summary>
        /// Called by the layout system
        /// Also see ILayoutElement
        /// </summary>
        public override void SetLayoutVertical()
        {
            // calculate inner width of each column (the minimum width as defined by the contents)
            foreach (var child in gridChildren)
            {
                Area area = child.area;

                var rowStart = Math.Clamp(area.columnStart, 0, Math.Min(area.columnEnd, m_Rows.Length - 1));
                var rowEnd = Math.Clamp(area.columnEnd, rowStart, m_Rows.Length - 1);
                var rowStartObj = m_Rows[rowStart];
                var rowEndObj = m_Rows[rowEnd];
                var rect = child.rectTransform;

                m_Tracker.Add(this, rect,
                    DrivenTransformProperties.AnchorMinY |
                    DrivenTransformProperties.AnchorMaxY |
                    DrivenTransformProperties.AnchoredPositionY |
                    DrivenTransformProperties.SizeDeltaY |
                    DrivenTransformProperties.PivotY);

                rect.anchorMin = new Vector2(rect.anchorMin.x, 1);
                rect.anchorMax = new Vector2(rect.anchorMin.x, 1);
                rect.sizeDelta = new Vector2(rect.sizeDelta.x, rowEndObj.bottomEdge - rowStartObj.topEdge);
                rect.pivot = new Vector2(rect.pivot.x, 1);
                rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, -rowStartObj.topEdge);

                //Debug.Log("FlexiGrid - resized object " + rect.name + " y=(" + rowStartObj.topEdge + " .. " + rowEndObj.bottomEdge + ")", this);
            }
        }

        protected void SetProperty1<T>(ref T field, T value)
            where T: ChangeNotifierBase
        {
            SetProperty(ref field, value);
            field.setDirtyCallback = this.SetDirty;
        }

        protected void SetProperty1<T>(ref T[] field, T[] value)
            where T : ChangeNotifierBase
        {
            SetProperty(ref field, value);
            foreach(var entry in field)
                entry.setDirtyCallback = this.SetDirty;
        }

        internal void NotifyDirty()
        {
            this.SetDirty();
        }

        [Serializable]
        public enum SizeMode
        {
            Fixed,
            Proportional,
            Auto
        }

        [Serializable]
        public class ColumnDefinition : RowColBase
        {
            [SerializeField]
            private float m_Width = 1;
            public float width
            {
                get => m_Width;
                set => SetProperty(ref m_Width, value);
            }

            [NonSerialized]
            internal float innerWidth;

            [NonSerialized]
            internal float actualWidth;

            [NonSerialized]
            internal float leftEdge;

            [NonSerialized]
            internal float rightEdge;
        }

        [Serializable]
        public class RowDefinition : RowColBase
        {
            [SerializeField]
            private float m_Height = 1;
            public float height
            {
                get => m_Height;
                set => SetProperty(ref m_Height, value);
            }

            [NonSerialized]
            internal float innerHeight;

            [NonSerialized]
            internal float actualHeight;

            [NonSerialized]
            internal float topEdge;

            [NonSerialized]
            internal float bottomEdge;
        }

        [Serializable]
        public class Area : ChangeNotifierBase
        {
            [SerializeField]
            protected int m_ColumnStart;
            public int columnStart
            {
                get => m_ColumnStart;
                set => SetProperty(ref m_ColumnStart, value);
            }

            [SerializeField]
            protected int m_ColumnEnd;
            public int columnEnd
            {
                get => m_ColumnEnd;
                set => SetProperty(ref m_ColumnEnd, value);
            }

            [SerializeField]
            protected int m_RowStart;
            public int rowStart
            {
                get => m_RowStart;
                set => SetProperty(ref m_RowStart, value);
            }

            [SerializeField]
            protected int m_RowEnd;
            public int rowEnd
            {
                get => m_RowEnd;
                set => SetProperty(ref m_RowEnd, value);
            }
        }

        [Serializable]
        public class NamedArea : ChangeNotifierBase
        {
            [SerializeField]
            private string m_Name;
            public string name
            {
                get => m_Name;
                set => SetProperty(ref m_Name, value);
            }

            [SerializeField]
            private Area m_Area;
            public Area area
            {
                get => m_Area;
                set => SetProperty1(ref m_Area, value);
            }
        }

        public class RowColBase : ChangeNotifierBase
        {
            [SerializeField]
            private SizeMode m_SizeMode = SizeMode.Proportional;
            public SizeMode sizeMode
            {
                get => m_SizeMode;
                set => SetProperty(ref m_SizeMode, value);
            }

            public bool autoSize => sizeMode == SizeMode.Auto;
            public bool isProportional => sizeMode == SizeMode.Proportional;
        }

        public class ChangeNotifierBase
        {
            internal Action setDirtyCallback;

            protected void SetDirty()
            {
                setDirtyCallback();
            }

            protected void SetProperty<T>(ref T field, T value)
            {
                field = value;
                SetDirty();
            }

            protected void SetProperty1<T>(ref T field, T value)
                where T : ChangeNotifierBase
            {
                SetProperty(ref field, value);
                field.setDirtyCallback = this.SetDirty;
            }
        }
    }
}
