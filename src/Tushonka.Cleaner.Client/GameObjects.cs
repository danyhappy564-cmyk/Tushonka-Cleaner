using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.InteropServices;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Tushonka.Cleaner.Client
{
    /// <summary>
    /// 게임(IL2CPP) 물체 수십만 개를 셀 때 쓰는 읽기 도구. 물체마다 C# 껍데기를 만들면 그 자체가 큰 부담이라
    /// 주소만 읽고, 종류는 게임이 가진 클래스 주소로 구분한다. 주 스레드에서만 쓴다.
    /// </summary>
    internal static class GameObjects
    {
        // il2cpp 배열 머리말: 물체 머리말(2칸) + 경계(1칸) + 길이(1칸)
        private static readonly int ArrayHeader = 4 * IntPtr.Size;

        /// <summary>메모리에 있는 T 전부의 주소. 배열을 쓰는 동안 <paramref name="keep"/>을 들고 있어야 한다.</summary>
        internal static IntPtr[] All<T>(out object keep) where T : Object
        {
            Il2CppReferenceArray<Object> array = Resources.FindObjectsOfTypeAll(Il2CppType.Of<T>());
            keep = array;
            if (array == null || array.Length == 0)
            {
                return Array.Empty<IntPtr>();
            }

            var pointers = new IntPtr[array.Length];
            Marshal.Copy(array.Pointer + ArrayHeader, pointers, 0, pointers.Length);
            return pointers;
        }

        internal static IntPtr ClassOf(IntPtr obj) => IL2CPP.il2cpp_object_get_class(obj);

        internal static bool Inherits(IntPtr klass, IntPtr parent) =>
            parent != IntPtr.Zero && (klass == parent || IL2CPP.il2cpp_class_is_subclass_of(klass, parent, false));

        internal static string ClassName(IntPtr klass)
        {
            string name = Marshal.PtrToStringUTF8(IL2CPP.il2cpp_class_get_name(klass)) ?? "?";
            string space = Marshal.PtrToStringUTF8(IL2CPP.il2cpp_class_get_namespace(klass));
            return string.IsNullOrEmpty(space) ? name : space + "." + name;
        }

        /// <summary>모드가 등록한 컴포넌트 클래스 주소 → 모드 번호. 아직 게임에 등록되지 않은 클래스는 빠진다.</summary>
        internal static Dictionary<IntPtr, int> ModComponentClasses()
        {
            var map = new Dictionary<IntPtr, int>();
            foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                int mod = ModRegistry.IndexOf(assembly);
                if (mod < 0)
                {
                    continue;
                }

                foreach (Type type in ModRegistry.SafeTypes(assembly))
                {
                    if (type.ContainsGenericParameters || !typeof(MonoBehaviour).IsAssignableFrom(type))
                    {
                        continue;
                    }

                    IntPtr klass = Il2CppClassPointerStore.GetNativeClassPointer(type);
                    if (klass != IntPtr.Zero)
                    {
                        map[klass] = mod;
                    }
                }
            }

            return map;
        }
    }
}
