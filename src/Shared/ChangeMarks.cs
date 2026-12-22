#nullable enable
using System.Collections.Generic;
using System.Linq;

namespace Tushonka.Cleaner;

public sealed record ChangeMark(string Mod, string Key, string From, string To, double AtSec);

/// <summary>
/// 설정을 바꾼 시점 기록. 그래프에 세로줄로 보여 바꾸기 전과 뒤를 비교하게 한다.
/// 슬라이더를 끄는 동안의 여러 번은 하나로 합친다. 어느 스레드에서 불러도 된다.
/// </summary>
public sealed class ChangeMarks
{
    public const int Max = 200;
    private const double MergeSec = 2;
    private readonly List<ChangeMark> _marks = [];

    public void Add(string mod, string key, string from, string to, double atSec)
    {
        lock (_marks)
        {
            var last = _marks.FindLastIndex(m => m.Mod == mod && m.Key == key);
            if (last >= 0 && atSec - _marks[last].AtSec < MergeSec)
            {
                from = _marks[last].From;
                _marks.RemoveAt(last);
            }

            if (from == to) return; // 바로 되돌림
            _marks.Add(new ChangeMark(mod, key, from, to, atSec));
            if (_marks.Count > Max) _marks.RemoveAt(0);
        }
    }

    public IReadOnlyList<ChangeMark> Between(double a, double b)
    {
        lock (_marks) return _marks.Where(m => m.AtSec >= a && m.AtSec <= b).ToArray();
    }
}
