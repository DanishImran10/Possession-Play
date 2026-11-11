
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[AddComponentMenu("Layout/Flow Layout Group")]
public class FlowLayoutGroup : LayoutGroup
{
    [Header("Spacing")]
    [SerializeField] private float _spacingX = 8f;
    [SerializeField] private float _spacingY = 8f;

    [Header("Cell Constraints")]
    [SerializeField] private float _maxCellWidth = 180f;

    [Header("Text Auto Sizing")]
    [SerializeField] private float _minFontSize = 10f;
    [SerializeField] private float _maxFontSize = 24f;

    private struct ChildLayout
    {
        public RectTransform Rect;
        public float Width;
        public float Height;
        public float X;
        public float Y;
    }

    private readonly List<ChildLayout> _children = new();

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
        CalculateChildrenLayout();

        float totalHeight = padding.vertical;

        if (_children.Count > 0)
        {
            float maxY = 0f;

            foreach (ChildLayout child in _children)
                maxY = Mathf.Max(maxY, child.Y + child.Height);

            totalHeight += maxY;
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
        CalculateChildrenLayout();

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
        CalculateChildrenLayout();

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

    private void CalculateChildrenLayout()
    {
        _children.Clear();

        float availableWidth =
            rectTransform.rect.width - padding.horizontal;

        float currentX = padding.left;
        float currentY = padding.top;
        float currentRowHeight = 0f;

        foreach (RectTransform child in rectChildren)
        {
            float preferredWidth =
                LayoutUtility.GetPreferredWidth(child);

            float width = Mathf.Min(
                preferredWidth,
                _maxCellWidth,
                availableWidth
            );

            // Configure text resizing only when cell exceeds max width.
            TMP_Text text = child.GetComponentInChildren<TMP_Text>();

            if (text != null)
            {
                text.enableAutoSizing = true;

                text.fontSizeMax = _maxFontSize;
                text.fontSizeMin = _minFontSize;

                // Keep text on a single line.
                text.textWrappingMode = TextWrappingModes.NoWrap;

                // Shrink first, then truncate if necessary.
                text.overflowMode = TextOverflowModes.Ellipsis;
            }

            // Apply constrained width before measuring height.
            float height = LayoutUtility.GetPreferredHeight(child);

            if (currentX > padding.left &&
                currentX + width > padding.left + availableWidth)
            {
                currentX = padding.left;
                currentY += currentRowHeight + _spacingY;
                currentRowHeight = 0f;
            }

            _children.Add(new ChildLayout
            {
                Rect = child,
                Width = width,
                Height = height,
                X = currentX,
                Y = currentY
            });

            currentX += width + _spacingX;
            currentRowHeight = Mathf.Max(currentRowHeight, height);
        }
    }
}