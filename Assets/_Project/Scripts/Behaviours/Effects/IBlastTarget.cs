using VrBaseline.Behaviours.Catalog;

namespace VrBaseline.Behaviours.Effects
{
    // Is told about explosions that reach it. The signal comes from whatever exploded.
    public interface IBlastTarget
    {
        void OnBlast(EventSignal signal);
    }
}
