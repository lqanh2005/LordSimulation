public static class ResidentProfessionSystem
{
    private const int NewcomerPriority = 100;

    private static readonly ProfessionType[] LaborDemandOrder =
    {
        ProfessionType.Doctor,
        ProfessionType.Teacher,
        ProfessionType.Guard,
        ProfessionType.Farmer,
        ProfessionType.Miner,
        ProfessionType.Lumberjack,
        ProfessionType.Craftsman
    };

    // Nghề tay chân được chia đều thợ với nhau (nghề chuyên môn Bác sĩ / Giáo viên / Lính không bị điều đi)
    private static readonly ProfessionType[] ManualLabor =
    {
        ProfessionType.Farmer,
        ProfessionType.Miner,
        ProfessionType.Lumberjack,
        ProfessionType.Craftsman
    };

    private static readonly int[] OpenSlotsByProfession = new int[(int)ProfessionType.Guard + 1];
    private static readonly int[] SurplusByProfession = new int[(int)ProfessionType.Guard + 1];
    private static readonly int[] EmployedByProfession = new int[(int)ProfessionType.Guard + 1];

    public static int ProcessMonthly(
        ResidentData[] residents,
        int residentCount,
        BuildingData[] buildings,
        int buildingCount)
    {
        if (residents == null || buildings == null)
            return 0;

        int changed = 0;
        for (int i = 0; i < residentCount; i++)
        {
            ref ResidentData r = ref residents[i];
            if (ResidentProfessionRules.TryGraduateStudent(ref r))
                changed++;
            else if (ResidentProfessionRules.TryAssignStudent(ref r))
                changed++;
        }

        for (int i = 0; i < OpenSlotsByProfession.Length; i++)
        {
            OpenSlotsByProfession[i] = 0;
            SurplusByProfession[i] = 0;
        }

        for (int p = 0; p < LaborDemandOrder.Length; p++)
        {
            ProfessionType profession = LaborDemandOrder[p];
            CountLaborSlots(
                profession, residents, residentCount, buildings, buildingCount,
                out OpenSlotsByProfession[(int)profession],
                out SurplusByProfession[(int)profession]);
        }

        for (int p = 0; p < LaborDemandOrder.Length; p++)
        {
            ProfessionType profession = LaborDemandOrder[p];

            while (OpenSlotsByProfession[(int)profession] > 0)
            {
                int bestIndex = FindBestCandidate(profession, residents, residentCount);
                if (bestIndex < 0)
                    break;

                ref ResidentData candidate = ref residents[bestIndex];
                ProfessionType previous = candidate.professionType;
                bool assigned = previous == ProfessionType.None
                    ? ResidentProfessionRules.TryAssignProfession(ref candidate, profession)
                    : ResidentProfessionRules.TryReassignIdleWorker(ref candidate, profession);
                if (!assigned)
                    break;

                OpenSlotsByProfession[(int)profession]--;
                if (previous != ProfessionType.None)
                {
                    OpenSlotsByProfession[(int)previous]++;
                    SurplusByProfession[(int)previous]--;
                }
                changed++;
            }
        }

        changed += BalanceManualLabor(residents, residentCount);
        return changed;
    }

    /// <summary>
    /// Chỗ làm xây trước (vd. Nông trại 6 chỗ) không giành hết người: nghề tay chân còn chỗ trống mà ít thợ hơn
    /// nghề khác từ 2 người trở lên thì điều một thợ sang (thợ hợp nghề mới nhất). Lặp tới khi đều;
    /// chênh 1 thì thôi để không đổi qua đổi lại mỗi tháng. Người bị điều mất chỗ làm cũ, ResidentAssignmentSystem xếp lại.
    /// Dùng OpenSlotsByProfession đã cập nhật ở vòng giao nghề phía trên.
    /// </summary>
    private static int BalanceManualLabor(ResidentData[] residents, int residentCount)
    {
        for (int p = 0; p < ManualLabor.Length; p++)
            EmployedByProfession[(int)ManualLabor[p]] = 0;
        for (int i = 0; i < residentCount; i++)
            for (int p = 0; p < ManualLabor.Length; p++)
                if (ResidentProfessionRules.CountsTowardLabor(in residents[i], ManualLabor[p]))
                    EmployedByProfession[(int)ManualLabor[p]]++;

        int changed = 0;
        for (int guard = 0; guard < residentCount && TryMoveOneWorker(residents, residentCount); guard++)
            changed++;
        return changed;
    }

    private static bool TryMoveOneWorker(ResidentData[] residents, int residentCount)
    {
        // Nghề nhận: còn chỗ, ít thợ nhất trước; nghề cho: nhiều thợ nhất trước
        for (int rank = 0; rank < ManualLabor.Length; rank++)
        {
            ProfessionType to = NthByEmployed(rank, true);
            if (OpenSlotsByProfession[(int)to] <= 0)
                continue;

            for (int donorRank = 0; donorRank < ManualLabor.Length; donorRank++)
            {
                ProfessionType from = NthByEmployed(donorRank, false);
                if (from == to || EmployedByProfession[(int)from] - EmployedByProfession[(int)to] < 2)
                    continue;

                int index = FindTransferCandidate(residents, residentCount, from, to);
                if (index < 0)
                    continue;

                ref ResidentData r = ref residents[index];
                r.professionType = to;
                ResidentAssignmentRules.ClearWorkAssignment(ref r);
                EmployedByProfession[(int)from]--;
                EmployedByProfession[(int)to]++;
                OpenSlotsByProfession[(int)from]++;
                OpenSlotsByProfession[(int)to]--;
                return true;
            }
        }
        return false;
    }

    /// <summary>Nghề tay chân thứ <paramref name="rank"/> theo số thợ (tăng dần hoặc giảm dần; hoà thì theo thứ tự ManualLabor).</summary>
    private static ProfessionType NthByEmployed(int rank, bool ascending)
    {
        System.Span<int> order = stackalloc int[4];
        for (int i = 0; i < ManualLabor.Length; i++)
            order[i] = i;
        for (int i = 1; i < ManualLabor.Length; i++)
            for (int j = i; j > 0; j--)
            {
                int a = EmployedByProfession[(int)ManualLabor[order[j - 1]]];
                int b = EmployedByProfession[(int)ManualLabor[order[j]]];
                if (ascending ? a <= b : a >= b)
                    break;
                (order[j - 1], order[j]) = (order[j], order[j - 1]);
            }
        return ManualLabor[order[rank]];
    }

    private static int FindTransferCandidate(ResidentData[] residents, int residentCount, ProfessionType from, ProfessionType to)
    {
        int bestIndex = -1;
        int bestScore = 0;
        for (int i = 0; i < residentCount; i++)
        {
            ref ResidentData r = ref residents[i];
            if (!ResidentProfessionRules.CountsTowardLabor(in r, from))
                continue;
            int score = ResidentSocialRules.GetProfessionAffinity(in r, to);
            if (score <= 0)
                continue;
            if (r.assignedWorkID < 0)
                score += NewcomerPriority;   // Thợ đang rảnh đi trước người đang làm
            if (score > bestScore)
            {
                bestScore = score;
                bestIndex = i;
            }
        }
        return bestIndex;
    }

    private static void CountLaborSlots(
        ProfessionType profession,
        ResidentData[] residents,
        int residentCount,
        BuildingData[] buildings,
        int buildingCount,
        out int openSlots,
        out int surplus)
    {
        int capacity = 0;
        int reserved = 0;
        for (int i = 0; i < buildingCount; i++)
        {
            capacity += ResidentProfessionRules.GetLaborCapacity(in buildings[i], profession);
            reserved += ResidentProfessionRules.GetReservedLaborCapacity(in buildings[i], profession);
        }

        int employed = 0;
        for (int i = 0; i < residentCount; i++)
        {
            if (ResidentProfessionRules.CountsTowardLabor(in residents[i], profession))
                employed++;
        }

        openSlots = capacity - employed;
        surplus = employed - reserved;
    }

    private static int FindBestCandidate(
        ProfessionType profession,
        ResidentData[] residents,
        int residentCount)
    {
        int bestIndex = -1;
        int bestScore = 0;

        for (int i = 0; i < residentCount; i++)
        {
            ref ResidentData r = ref residents[i];
            int score;

            if (ResidentProfessionRules.CanReceiveProfession(in r))
            {
                int affinity = ResidentSocialRules.GetProfessionAffinity(in r, profession);
                if (affinity <= 0)
                    continue;
                score = NewcomerPriority + affinity;
            }
            else if (ResidentProfessionRules.IsIdleWorker(in r)
                && r.professionType != profession
                && SurplusByProfession[(int)r.professionType] > 0)
            {
                score = ResidentSocialRules.GetProfessionAffinity(in r, profession);
            }
            else
            {
                continue;
            }

            if (score > bestScore)
            {
                bestScore = score;
                bestIndex = i;
            }
        }

        return bestIndex;
    }
}
