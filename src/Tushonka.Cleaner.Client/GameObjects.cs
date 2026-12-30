using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Il2CppInterop.Runtime.Runtime;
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

        private static readonly int CachedPtrOffset = (int)IL2CPP.il2cpp_field_get_offset(
            IL2CPP.GetIl2CppField(Il2CppClassPointerStore<Object>.NativeClassPtr, "m_CachedPtr"));

        /// <summary>목록을 뜬 뒤 여러 화면에 걸쳐 볼 때: 그 사이 게임이 없앤 물체인지. 없앤 물체에 이름·장면을 물으면 오류가 난다.</summary>
        internal static bool Alive(IntPtr obj) => Marshal.ReadIntPtr(obj, CachedPtrOffset) != IntPtr.Zero;

        internal static IntPtr ClassOf(IntPtr obj) => IL2CPP.il2cpp_object_get_class(obj);

        internal static bool Inherits(IntPtr klass, IntPtr parent) =>
            parent != IntPtr.Zero && (klass == parent || IL2CPP.il2cpp_class_is_subclass_of(klass, parent, false));

        internal static string ClassName(IntPtr klass)
        {
            string name = Marshal.PtrToStringUTF8(IL2CPP.il2cpp_class_get_name(klass)) ?? "?";
            string space = Marshal.PtrToStringUTF8(IL2CPP.il2cpp_class_get_namespace(klass));
            return string.IsNullOrEmpty(space) ? name : space + "." + name;
        }

        // 클래스 주소 → 모드 번호(-1 = 모드 것이 아님). 게임이 도는 동안 클래스 주소는 바뀌지 않는다.
        private static readonly Dictionary<IntPtr, int> s_modOfClass = new Dictionary<IntPtr, int>();

        /// <summary>
        /// 이 컴포넌트를 만든 모드의 번호, 게임 것이면 -1. 살아 있는 물체의 C# 쪽을 한 번 보고 클래스마다 기억한다.
        /// 모든 모드의 형식을 훑어 표를 만들면 처음 셀 때 게임이 2초 가까이 멈추고, 형식 하나만 못 읽어도(그 모드가 찾는 다른 모드가 없을 때) 세는 일이 통째로 실패한다.
        /// </summary>
        internal static int ModOf(IntPtr obj, IntPtr klass)
        {
            if (s_modOfClass.TryGetValue(klass, out int mod))
            {
                return mod;
            }

            mod = -1;
            if (RuntimeSpecificsStore.IsInjected(klass))
            {
                IntPtr handle = ClassInjectorBase.GetGcHandlePtrFromIl2CppObject(obj);
                object managed = handle != IntPtr.Zero ? GCHandle.FromIntPtr(handle).Target : null;
                if (managed == null)
                {
                    return -1; // 이 물체로는 모른다. 같은 클래스의 다음 물체로 다시 본다
                }

                mod = ModRegistry.IndexOf(managed.GetType().Assembly);
            }

            s_modOfClass[klass] = mod;
            return mod;
        }
    }
}
