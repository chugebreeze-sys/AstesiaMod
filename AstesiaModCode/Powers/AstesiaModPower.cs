using BaseLib.Abstracts;
using BaseLib.Extensions;
using AstesiaMod.AstesiaModCode.Config;
using AstesiaMod.AstesiaModCode.Extensions;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Localization;

namespace AstesiaMod.AstesiaModCode.Powers;

public abstract class AstesiaModPower : CustomPowerModel
{
    public override string CustomPackedIconPath => $"{Id.Entry.RemovePrefix().ToLowerInvariant()}.png".PowerImagePath();
    public override string CustomBigIconPath => $"{Id.Entry.RemovePrefix().ToLowerInvariant()}.png".BigPowerImagePath();

    public override LocString Description
    {
        get
        {
            if (AstesiaBalanceMode.IsUnleashed)
            {
                string key = Id.Entry + ".unleashedDescription";
                if (LocString.Exists("powers", key))
                {
                    return new LocString("powers", key);
                }
            }
            return base.Description;
        }
    }

    protected override string SmartDescriptionLocKey
    {
        get
        {
            if (AstesiaBalanceMode.IsUnleashed)
            {
                string key = Id.Entry + ".unleashedSmartDescription";
                if (LocString.Exists("powers", key))
                {
                    return key;
                }
            }
            return base.SmartDescriptionLocKey;
        }
    }

    public abstract override PowerType Type { get; }
    public abstract override PowerStackType StackType { get; }
}