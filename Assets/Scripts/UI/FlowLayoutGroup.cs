
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[AddComponentMenu("Layout/Flow Layout Group")]
public class FlowLayoutGroup : LayoutGroup
{
    [Header("Spacing")]
    [SerializeField] private float _spacingX;
    [SerializeField] private float _spacingY;

    [Header("Cell Constraints")]
    [SerializeField] private float _maxCellWidth;

    [Header("Text Auto Sizing")]
    [SerializeField] private float _minFontSize;
    [SerializeField] private float _maxFontSize;

    private struct ChildLayout
    {
        public RectTransform Rect;

        public float Width;
        public float Height;

        public float X;
        public float Y;

        public int Row;
    }

    private readonly List<ChildLayout> _children = new();
    private readonly List<float> _rowHeights = new();

    protected override void OnEnable()
    {
        base.OnEnable();

        ConfigureTextComponents();

        SetDirty();
    }

    /// <summary>
    /// Configures TMP before Unity begins its layout calculations.
    /// Also useful when new children are added dynamically.
    /// </summary>
    public void RefreshLayout()
    {
        ConfigureTextComponents();
        SetDirty();
    }

    private void ConfigureTextComponents()
    {
        TMP_Text[] texts = GetComponentsInChildren<TMP_Text>(true);

        foreach (TMP_Text text in texts)
        {
            text.enableAutoSizing = true;

            text.fontSizeMax = _maxFontSize;
            text.fontSizeMin = _minFontSize;

            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Ellipsis;
        }
    }

    public override void CalculateLayoutInputHorizontal()
    {
        base.CalculateLayoutInputHorizontal();

        SetLayoutInputForAxis(
            padding.horizontal,
            padding.horizontal,
            -1,
            0
        );
    }

    public override void CalculateLayoutInputVertical()
    {
        CalculateVerticalLayout();

        float totalHeight = padding.vertical;

        if (_rowHeights.Count > 0)
        {
            foreach (float rowHeight in _rowHeights)
                totalHeight += rowHeight;

            totalHeight += _spacingY * (_rowHeights.Count - 1);
        }

        SetLayoutInputForAxis(
            totalHeight,
            totalHeight,
            -1,
            1
        );
    }

    public override void SetLayoutHorizontal()
    {
        CalculateHorizontalLayout();

        foreach (ChildLayout child in _children)
        {
            SetChildAlongAxis(
                child.Rect,
                0,
                child.X,
                child.Width
            );
        }
    }

    public override void SetLayoutVertical()
    {
        foreach (ChildLayout child in _children)
        {
            SetChildAlongAxis(
                child.Rect,
                1,
                child.Y,
                child.Height
            );
        }
    }

    /// <summary>
    /// Calculates child widths, horizontal positions and row assignments.
    /// Does not measure heights.
    /// </summary>
    private void CalculateHorizontalLayout()
    {
        _children.Clear();

        float availableWidth = Mathf.Max(
            0f,
            rectTransform.rect.width - padding.horizontal
        );

        float rightLimit = padding.left + availableWidth;

        float currentX = padding.left;
        int currentRow = 0;

        foreach (RectTransform child in rectChildren)
        {
            float preferredWidth =
                LayoutUtility.GetPreferredWidth(child);

            float width = Mathf.Min(
                preferredWidth,
                _maxCellWidth,
                availableWidth
            );

            width = Mathf.Max(0f, width);

            // Move to the next row when this child cannot fit.
            if (currentX > padding.left &&
                currentX + width > rightLimit)
            {
                currentX = padding.left;
                currentRow++;
            }

            _children.Add(new ChildLayout
            {
                Rect = child,
                Width = width,
                X = currentX,
                Row = currentRow
            });

            currentX += width + _spacingX;
        }
    }

    /// <summary>
    /// Calculates preferred heights after horizontal dimensions
    /// have been established by Unity's horizontal layout pass.
    /// </summary>
    private void CalculateVerticalLayout()
    {
        _rowHeights.Clear();

        // Calculate each child's preferred height.
        for (int i = 0; i < _children.Count; i++)
        {
            ChildLayout child = _children[i];

            child.Height = LayoutUtility.GetPreferredHeight(child.Rect);

            _children[i] = child;

            while (_rowHeights.Count <= child.Row)
                _rowHeights.Add(0f);

            _rowHeights[child.Row] = Mathf.Max(
                _rowHeights[child.Row],
                child.Height
            );
        }

        // Calculate each row's vertical position.
        float currentY = padding.top;

        for (int row = 0; row < _rowHeights.Count; row++)
        {
            for (int i = 0; i < _children.Count; i++)
            {
                ChildLayout child = _children[i];

                if (child.Row != row)
                    continue;

                child.Y = currentY;
                _children[i] = child;
            }

            currentY += _rowHeights[row] + _spacingY;
        }
    }

}
