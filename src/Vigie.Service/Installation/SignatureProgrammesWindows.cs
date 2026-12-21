using Vigie.Service.Canal;

namespace Vigie.Service.Installation;

public sealed class SignatureProgrammesWindows : ISignatureProgrammes
{
    public bool TousSignes(string dossierProgramme)
    {
        if (!Directory.Exists(dossierProgramme))
        {
            return false;
        }

        var exe = Directory.GetFiles(dossierProgramme, "*.exe", SearchOption.TopDirectoryOnly);
        if (exe.Length == 0)
        {
            return false;
        }

        return exe.All(SignatureAuthenticode.EstSigne);
    }
}
