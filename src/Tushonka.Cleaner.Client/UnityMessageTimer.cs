using System;
using System.Collections.Generic;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.Runtime;

namespace Tushonka.Cleaner.Client
{
    /// <summary>
    /// Times a mod component's Unity message (Update, LateUpdate, FixedUpdate, OnGUI) from the outside. The game calls
    /// such a method through the address in its il2cpp method record, and .NET compiles the small ones right into
    /// the bridge behind that address, so a Harmony patch on them is never reached. Swapping the address for a
    /// timing function covers the whole call no matter what got merged inside.
    /// </summary>
    internal static unsafe class UnityMessageTimer
    {
        private delegate void Message(IntPtr self, IntPtr method);

        private static readonly Dictionary<IntPtr, Message> s_wrapped = new Dictionary<IntPtr, Message>(); // also keeps the delegates alive

        /// <summary>False when the game does not know this class or it does not declare the message itself.</summary>
        public static bool Wrap(Type type, string name, Func<long> enter, Action<long> leave)
        {
            IntPtr klass = Il2CppClassPointerStore.GetNativeClassPointer(type);
            IntPtr method = klass == IntPtr.Zero ? IntPtr.Zero : IL2CPP.il2cpp_class_get_method_from_name(klass, name, 0);
            if (method == IntPtr.Zero || IL2CPP.il2cpp_method_get_class(method) != klass)
            {
                return false;
            }

            if (s_wrapped.ContainsKey(method))
            {
                return true;
            }

            var record = UnityVersionHandler.Wrap((Il2CppMethodInfo*)method);
            if (record.MethodPointer == IntPtr.Zero)
            {
                return false;
            }

            var original = (delegate* unmanaged[Cdecl]<IntPtr, IntPtr, void>)record.MethodPointer;
            Message timed = (self, info) =>
            {
                long state = enter();
                original(self, info); // the bridge catches the mod's exceptions, so leave() always runs
                leave(state);
            };
            s_wrapped[method] = timed;
            IntPtr address = System.Runtime.InteropServices.Marshal.GetFunctionPointerForDelegate(timed);
            record.MethodPointer = address;
            record.VirtualMethodPointer = address;
            return true;
        }
    }
}
