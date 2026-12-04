using System.Collections.Generic;
using System.Runtime.Serialization;
using ZergRush.Alive;

namespace ZergRush
{
    public class ZRUpdateFromHelper
    {
        // Optional boundary for a partial model. Excluded multi-reference edges are detached
        // before their target is visited. Ordinary full copies keep the default behavior.
        public System.Func<object, bool> IncludeReference { get; set; }
        // A detached projection can bind a live owned child to a reference-only shell.
        // Its data is supplied separately by the projection that owns that child.
        public System.Func<object, bool> ReferenceOnly { get; set; }
        ZRObjectIDGenerator generator = new ();
        Dictionary<long, object> alreadyUpdated = new Dictionary<long, object>();
        HashSet<object> registeredTargets = new HashSet<object>();

        // call before use if want to reuse allocated memory
        public void Reuse()
        {
            generator.Clear();
            alreadyUpdated.Clear();
            registeredTargets.Clear();
            IncludeReference = null;
            ReferenceOnly = null;
        }
        
        public bool TryLoadAlreadyUpdatedLivable<T>(T source, ref T target, bool insideLivableContainer) where T : Livable
        {
            if (IncludeReference != null && !IncludeReference(source)) { target = null; return true; }
            var id = generator.GetId(source, out var firstTime);
            if (firstTime)
            {
                // there are cases where target is bounded to source instance and then encountered for different source
                // in this case we need to create new target instance to prevent already isud target instance override with different data
                // symptoms of this bug is same instance of object contains in alreadyUpdated dict for different source ids.
                if (registeredTargets.Add(target) == false)
                {
                    target = (T)((ICloneInst)source).NewInst();
                }
                alreadyUpdated[id] = target;

                if (source.isAlive)
                {
                    return !insideLivableContainer;
                }
                
                return false;
            }
            else
            {
                target = (T)alreadyUpdated[id];
                if (ReferenceOnly != null && ReferenceOnly(source)) return true;
                if (source.isAlive)
                {
                    return !insideLivableContainer;
                }
                return true;
            }
        }

        public bool TryLoadAlreadyUpdated<T>(T source, ref T target)
        {
            if (IncludeReference != null && !IncludeReference(source)) { target = default; return true; }
            var id = generator.GetId(source, out var firstTime);
            if (firstTime)
            {
                // there are cases where target is bounded to source instance and then encountered for different source
                // in this case we need to create new target instance to prevent already isud target instance override with different data
                // symptoms of this bug is same instance of object contains in alreadyUpdated dict for different source ids.
                if (registeredTargets.Add(target) == false)
                {
                    target = (T)((ICloneInst)source).NewInst();
                }
                alreadyUpdated[id] = target;
                return false;
            }
            else
            {
                target = (T)alreadyUpdated[id];
                return true;
            }
        }
    }
}
