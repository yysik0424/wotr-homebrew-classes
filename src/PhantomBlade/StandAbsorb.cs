using Kingmaker.UnitLogic;

namespace PhantomBlade
{
    // Preserve the serialized component name and the indexes of the other StandBuff components.
    // Existing saves can restore this slot without subscribing to either damage event.
    public sealed class StandAbsorb : UnitFactComponentDelegate { }
}
