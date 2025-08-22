using Unity.Entities;

namespace Tools.Pool.Components
{
    public struct ActiveTag : IEnableableComponent,IComponentData
    {
        public bool Active;
    }        

}