
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[AddComponentMenu("Layout/Flow Layout Group")]
public class FlowLayoutGroup : LayoutGroup
{
    [SerializeField] private float _spacingX = 8f;
    [SerializeField] private float _spacingY = 8f;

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
            float width = LayoutUtility.GetPreferredWidth(child);
            float height = LayoutUtility.GetPreferredHeight(child);

            // Move to the next row if this child doesn't fit.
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
