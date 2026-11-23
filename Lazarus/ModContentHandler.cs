using Dusk;

namespace Lazarus
{
    internal class ModContentHandler : ContentHandler<ModContentHandler>
    {
        internal LazarusEnemyAssets? lazarusEnemyAssets;




        public class LazarusEnemyAssets(DuskMod mod, string filePath) : AssetBundleLoader<LazarusEnemyAssets>(mod, filePath)
        {

        }

        public ModContentHandler(DuskMod mod) : base(mod)
        {
            RegisterContent("lazarusdef", out lazarusEnemyAssets);
        }
    }
}
