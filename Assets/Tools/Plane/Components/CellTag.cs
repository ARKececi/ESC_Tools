using Tools.Plane.Enums;
using Unity.Entities;

namespace Tools.Plane.Components
{
    public struct CellTag : IComponentData
    {
        public bool IsVisible;
        public IsColorEnum  ColorEnum;
    }
}