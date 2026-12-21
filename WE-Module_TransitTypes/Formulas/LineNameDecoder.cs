using System;
using Colossal.Entities;
using Colossal.IO.AssetDatabase.Internal;
using Game.Buildings;
using Game.Common;
using Game.Prefabs;
using WE_Module_TransitTypes.BridgeWE;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Game.Routes;
using Game.UI;
using Unity.Entities;
using UnityEngine;
using SubObject = Game.Objects.SubObject;

namespace WE_Module_TransitTypes.Formulas
{
    public class LineNameDecoder
    {
        internal const string LINE_NAME_PATTERN_VAR = "lineNamePattern";
        internal const string LINETYPE_VAR = "lineType";
        private const string SUBBUILDING_ONLY_VAR = "SUBBUILDING_ONLY";
        private const string CURRENT_INDEX_VAR = "$idx";

        private static NameSystem _nameSystem;
        private static readonly Dictionary<Entity, (HashSet<LineDescriptor> desc, int frameCalcuated)> m_cacheData = [];

        /**
         * From SEV-Mod of rodrigmatrix
         * src: https://github.com/rodrigmatrix/StationEntranceVisuals/blob/main/StationEntranceVisuals/Formulas/LinesUtils.cs
         */
        private static HashSet<LineDescriptor> GetLines(EntityManager entityManager, Entity selectedEntity,
            bool iterateToOwner)
        {
            if (iterateToOwner)
            {
                while (entityManager.TryGetComponent<Owner>(selectedEntity, out var buildingOwner))
                {
                    selectedEntity = buildingOwner.m_Owner;
                }
            }

            if (m_cacheData.TryGetValue(selectedEntity, out var data) && Time.frameCount - data.frameCalcuated < 120)
            {
                return data.desc;
            }

            var lineNumberList = new HashSet<LineDescriptor>();
            m_cacheData[selectedEntity] = (lineNumberList, Time.frameCount);
            ExtractLines(entityManager, selectedEntity, lineNumberList);
            if (entityManager.TryGetBuffer(selectedEntity, true, out DynamicBuffer<SubObject> subObjects))
            {
                foreach (var subObject in subObjects)
                {
                    ExtractLines(entityManager, subObject.m_SubObject, lineNumberList);
                }
            }

            if (entityManager.TryGetBuffer(selectedEntity, true, out DynamicBuffer<InstalledUpgrade> upgrades))
            {
                foreach (var upgrade in upgrades)
                {
                    GetLines(entityManager, upgrade.m_Upgrade, false).ForEach((x) => lineNumberList.Add(x));
                }
            }

            return lineNumberList;
        }

        /**
         * From SEV-Mod of rodrigmatrix
         * src: https://github.com/rodrigmatrix/StationEntranceVisuals/blob/main/StationEntranceVisuals/Formulas/LinesUtils.cs
         */
        private static void ExtractLines(EntityManager entityManager, Entity selectedEntity,
            HashSet<LineDescriptor> lineNumberList)
        {
            if (entityManager.TryGetBuffer(selectedEntity, true, out DynamicBuffer<ConnectedRoute> routes))
            {
                foreach (var route in routes)
                {
                    if (entityManager.TryGetComponent<Owner>(route.m_Waypoint, out var owner) &&
                        entityManager.TryGetComponent<PrefabRef>(owner.m_Owner, out var prefabRef) &&
                        entityManager.TryGetComponent<TransportLineData>(prefabRef.m_Prefab, out var lineData) &&
                        entityManager.TryGetComponent<Game.Routes.Color>(owner.m_Owner, out var lineColor) &&
                        entityManager.TryGetComponent<RouteNumber>(owner.m_Owner, out var lineNumber))
                    {
                        lineNumberList.Add(new LineDescriptor(owner.m_Owner, lineData.m_TransportType,
                            lineData.m_CargoTransport, lineData.m_PassengerTransport,
                            WERouteFn.GetTransportLineNumber(owner.m_Owner), lineNumber.m_Number,
                            GetSmallLineName(owner, lineNumber), lineColor.m_Color));
                    }
                }
            }
        }

        /**
         * From SEV-Mod of rodrigmatrix
         * src: https://github.com/rodrigmatrix/StationEntranceVisuals/blob/main/StationEntranceVisuals/Formulas/LinesUtils.cs
         */
        internal static HashSet<LineDescriptor> GetFilteredLinesList(Entity buildingRef, string lineType,
            bool iterateToOwner)
        {
            var entityManager = World.DefaultGameObjectInjectionWorld.EntityManager;
            _nameSystem ??= World.DefaultGameObjectInjectionWorld.GetOrCreateSystemManaged<NameSystem>();
            var lineNumberList = GetLines(entityManager, buildingRef, iterateToOwner);

            if (lineType == "All")
            {
                return lineNumberList;
            }

            var lineTypes = lineType.Split(',')
                .Select(x =>
                    Enum.TryParse<TransportType>(x, out var transportType) ? transportType as TransportType? : null)
                .Where(x => x.HasValue).Select(x => x.Value).ToList();

            return lineTypes.Count > 0
                ? lineNumberList.Where(x => lineTypes.Contains(x.TransportType)).ToHashSet()
                : lineNumberList;
        }

        /**
         * From SEV-Mod of rodrigmatrix
         * src: https://github.com/rodrigmatrix/StationEntranceVisuals/blob/main/StationEntranceVisuals/Formulas/LinesUtils.cs
         */
        private static string GetSmallLineName(Owner owner, RouteNumber routeNumber)
        {
            var lineName = _nameSystem.GetRenderedLabelName(owner.m_Owner).Split(' ').LastOrDefault();
            return lineName is { Length: >= 1 and <= 3 } ? lineName : routeNumber.m_Number.ToString();
        }

        /**
         * From SEV-Mod of rodrigmatrix
         * src: https://github.com/rodrigmatrix/StationEntranceVisuals/blob/main/StationEntranceVisuals/Formulas/LinesUtils.cs
         */
        public static int GetLineCount(Entity buildingRef, Dictionary<string, string> vars) =>
            vars.TryGetValue(LINETYPE_VAR, out var lineType)
                ? GetFilteredLinesList(buildingRef, lineType, !vars.ContainsKey(SUBBUILDING_ONLY_VAR)).Count
                : -1;
        
        internal static HashSet<LineDescriptor> GetPatternFilteredLinesList(Entity buildingRef, Dictionary<string,
                string> vars)
        {
            vars.TryGetValue((LINE_NAME_PATTERN_VAR), out var linePattern);
            vars.TryGetValue((LINETYPE_VAR), out var lineType);
            HashSet<LineDescriptor> lines =
                GetFilteredLinesList(buildingRef, lineType, !vars.ContainsKey(SUBBUILDING_ONLY_VAR));

            HashSet<LineDescriptor> filteredLines = new HashSet<LineDescriptor>();
            foreach (var line in lines)
            {
                if (LineNameMatchesRegex(line.Acronym, linePattern))
                {
                    filteredLines.Add(line);
                }
            }

            return filteredLines;
        }

        public static int GetFilteredLineCount(Entity buildingRef, Dictionary<string, string> vars)
        {
            HashSet<LineDescriptor> lines = GetPatternFilteredLinesList(buildingRef, vars);
            if (lines is null)
                return -1;
            return lines.Count;
        }

        /**
         * WE accessible static function to evaluate if the building contains a connected line with an Acronym (Name)
         * that matches the Regex value stored in the 'lineNamePattern' WE-Variable
         */
        public static bool ContainsLineWithPattern(Entity buildingRef, Dictionary<string, string> vars)
        {
            vars.TryGetValue((LINE_NAME_PATTERN_VAR), out var linePattern);
            vars.TryGetValue((LINETYPE_VAR), out var lineType);
            HashSet<LineDescriptor> lines =
                GetFilteredLinesList(buildingRef, lineType, !vars.ContainsKey(SUBBUILDING_ONLY_VAR));
            foreach (var line in lines)
            {
                try
                {
                    if(LineNameMatchesRegex(line.Acronym, linePattern))
                        return true;
                }
                catch (Exception e)
                {
                    return false;
                }
            }

            return false;
        }

        internal static bool LineNameMatchesRegex(String lineName, String regex)
        {
            try
            {
                return Regex.IsMatch(lineName, regex, RegexOptions.IgnoreCase);
            }
            catch (Exception e)
            {
                return false;
            }
        }

        public static LineDescriptor GetFilteredLineData(Entity buildingRef, Dictionary<string, string> vars)
        {
            vars.TryGetValue((LINETYPE_VAR), out var lineType);
            vars.TryGetValue(CURRENT_INDEX_VAR, out var idxStr);
            int.TryParse(idxStr, out int idx);
            HashSet<LineDescriptor> linesList = GetPatternFilteredLinesList(buildingRef, vars);
            return linesList.ElementAt(idx);
        }
            
    }
}