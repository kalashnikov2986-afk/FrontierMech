using UnityEngine;

//---------------------------
// 阵型
//---------------------------
public interface IFormation
{
    public enum FormationType
    {
        Line,
        Rectangle,
        VShape,
        Triangle,
        Max
    }
    Vector3 GetLocalOffset(int index);

    public FormationType GetFormationType();
}

//-----------------------------------
// 阵型工厂（仅保留必要创建参数）
//-----------------------------------
public static class FormationFactory
{
    public static IFormation Create(IFormation.FormationType type, float spacing = 2f, int widthCols = 5)
    {
        switch (type)
        {
            case IFormation.FormationType.Line:
                return new LineFormation(spacing);
            case IFormation.FormationType.Rectangle:
                return new RectFormation(widthCols, spacing);
            case IFormation.FormationType.VShape:
                return new VFormation(spacing);
            case IFormation.FormationType.Triangle:
                return new TriangleFormation(spacing);
            default:
                return new LineFormation(spacing);
        }
    }
}