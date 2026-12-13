// 261213 AMD#1
using UnityEngine;
namespace HarvestEras {
    [CreateAssetMenu(menuName="拾穗纪/平衡方案",fileName="RiceProfile")]
    public sealed class RiceBalance:ScriptableObject {
        public RiceRules rules=new RiceRules();
    }
}
