using UnityEngine;
namespace Sigilla
{
    public static class Palette
    {
        static Color From(string hex) { if (!ColorUtility.TryParseHtmlString("#" + hex, out var c)) throw new System.ArgumentException(hex); return c; }
        public static readonly Color Limestone = From("CAB58B"), Plaster = From("E6D8B9"), Terracotta = From("B35440"), Sea = From("315B6A"), Olive = From("61724C"), Corruption = From("493C58"), Gold = From("F4CB72");
        public static readonly Color WarmSun = From("FFE6B8"), Sky = From("8FB3B9"), Shadow = From("25364A"), Earth = From("967B57"), Bronze = From("95643B"), Wood = From("6E4938"), Skin = From("C39169"), HeroCloth = From("345B71"), HeroLinen = From("E5D7B3"), Enemy = From("614866"), Danger = From("CB5148"), Wet = From("4BADCA"), Lightning = From("F7DE8A"), Ink = From("1C2732"), LightText = From("F4E9D1");
    }
}