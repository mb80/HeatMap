using System;
using System.Linq;
using UnityEngine;
using Verse;
using Verse.Noise;

namespace HeatMap
{
	public class HeatMapSettings: ModSettings
	{
		//cost settings
		public const float boxSize = 62f;
		public const int gradientSteps = 5;
		
		//user settings
		public bool overrideVanillaOverlay = true;
		public bool showIndoorsOnly = true;
		public int opacity = 30;
		public int updateDelay = 100;
		public bool showOutdoorThermometer = true;
		public int outdoorThermometerOpacity = 30;
		public bool outdoorThermometerFixed = false;
		public float outdoorThermometerRight = 8f + boxSize; // 8f + 62f (_boxSize)
		public float outdoorThermometerTop = 8f;
		public bool showTemperatureOverRooms = true;
		
		public bool useCustomRange = true;
		public int customRangeMin = 11;
		public int customRangeMax = 31;
		public int customRangeComfortMin = 19; //needs investigation
		public int customRangeComfortMax = 23; //needs investigation
		
		public float[] gradientHue = [];

		protected HeatMapSettings _defaults = null;

		
		protected void InitDefaults()
		{
			if (_defaults == null)
				_defaults = new HeatMapSettings();
			
			if (gradientHue == null || gradientHue.Length != gradientSteps)
			{
				gradientHue = new float[gradientSteps];
				for (int i = 0; i < gradientSteps; i++)
				{
					gradientHue[i] = 240f - 60f * i; // Same formula as original: blue->cyan->green->yellow->red
					// Log.Message("gradientHue " + i +" : " + gradientHue[i]);
				}
			}
		}
		
		public override void ExposeData()
		{
			base.ExposeData();
			InitDefaults();
			Scribe_Values.Look(ref overrideVanillaOverlay, "overrideVanillaOverlay", _defaults.overrideVanillaOverlay);
			Scribe_Values.Look(ref showIndoorsOnly, "showIndoorsOnly", _defaults.showIndoorsOnly);
			Scribe_Values.Look(ref opacity, "opacity", _defaults.opacity);
			Scribe_Values.Look(ref updateDelay, "updateDelay", _defaults.updateDelay);
			Scribe_Values.Look(ref showOutdoorThermometer, "showOutdoorThermometer", _defaults.showOutdoorThermometer);
			Scribe_Values.Look(ref outdoorThermometerOpacity, "outdoorThermometerOpacity", _defaults.outdoorThermometerOpacity);
			Scribe_Values.Look(ref outdoorThermometerFixed, "outdoorThermometerFixed", _defaults.outdoorThermometerFixed);
			Scribe_Values.Look(ref outdoorThermometerRight, "outdoorThermometerRight", _defaults.outdoorThermometerRight);
			Scribe_Values.Look(ref outdoorThermometerTop, "outdoorThermometerTop", _defaults.outdoorThermometerTop);
			Scribe_Values.Look(ref showTemperatureOverRooms, "showTemperatureOverRooms", _defaults.showTemperatureOverRooms);
			Scribe_Values.Look(ref useCustomRange, "useCustomRange", _defaults.useCustomRange);
			Scribe_Values.Look(ref customRangeMin, "customRangeMin", _defaults.customRangeMin);
			Scribe_Values.Look(ref customRangeMax, "customRangeMax", _defaults.customRangeMax);
			Scribe_Values.Look(ref customRangeComfortMin, "customRangeComfortMin", _defaults.customRangeComfortMin);
			Scribe_Values.Look(ref customRangeComfortMax, "customRangeComfortMax", _defaults.customRangeComfortMax);
    
			// Save/load the gradient values
			for (int i = 0; i < gradientSteps; i++)
			{
				Scribe_Values.Look(ref gradientHue[i], $"gradientHue{i}", 240f - 60f * i);
			}
			// Log.Message("gradientHue: " + string.Join(", ", gradientHue));
			
			HeatMap.Instance?.ResetAll();

		}

		public void DoWindowContents(Rect inRect)
		{
			InitDefaults();
			if (Find.WindowStack.currentlyDrawnWindow.draggable == false)
				Find.WindowStack.currentlyDrawnWindow.draggable = true;
			
			var listing = new Listing_Standard { ColumnWidth = (inRect.width - 34f) / 2f };
			
			listing.Begin(inRect);
			listing.Gap(16f);
			
			// Override vanilla overlay
			bool oldOverrideVanillaOverlay = overrideVanillaOverlay;
			listing.CheckboxLabeled(
				"FALCHM.OverrideVanillaOverlay".Translate(),
				ref overrideVanillaOverlay,
				"FALCHM.OverrideVanillaOverlayDesc".Translate(new NamedArgument(true, "default")));
			if (oldOverrideVanillaOverlay != overrideVanillaOverlay) ResetAll();
			
		    // Show indoors only
		    bool oldIndoorsValue = showIndoorsOnly;
		    listing.CheckboxLabeled(
		        "FALCHM.ShowIndoorsOnly".Translate(),
		        ref showIndoorsOnly,
		        "FALCHM.ShowIndoorsOnlyDesc".Translate(new NamedArgument(true, "default")));
		    if (oldIndoorsValue != showIndoorsOnly) ResetAll();

		    // Opacity slider
		    int oldOpacity = opacity;
		    listing.Label("FALCHM.OverlayOpacity".Translate() + ": " + opacity, -1,
			    (TipSignal)"FALCHM.OverlayOpacityDesc".Translate(new NamedArgument(_defaults.opacity, "default")));
		    opacity = (int)listing.Slider(opacity, 0f, 100f);
		    if (oldOpacity != opacity) ResetAll();

		    // Update delay
		    int oldUpdateDelay = updateDelay;
		    listing.Label("FALCHM.UpdateDelay".Translate() + ": " + updateDelay, -1f,
			    (TipSignal)"FALCHM.UpdateDelayDesc".Translate(new NamedArgument(_defaults.updateDelay, "default")));
		    updateDelay = (int)listing.Slider(updateDelay, 1f, 9999f);
		    if (oldUpdateDelay != updateDelay) ResetAll();

		    listing.Gap(12f);

		    // Outdoor thermometer settings
		    bool oldShowThermometer = showOutdoorThermometer;
		    listing.CheckboxLabeled(
		        "FALCHM.ShowOutDoorThermometer".Translate(),
		        ref showOutdoorThermometer,
		        "FALCHM.ShowOutDoorThermometerDesc".Translate(new NamedArgument(true, "default")));
		    if (oldShowThermometer != showOutdoorThermometer) ResetAll();

		    if (showOutdoorThermometer)
		    {
		        listing.Label("FALCHM.ThermometerOpacity".Translate() + ": " + outdoorThermometerOpacity, -1f,
			        (TipSignal)"FALCHM.ThermometerOpacityDesc".Translate(new NamedArgument(_defaults.outdoorThermometerOpacity, "default")));
		        int oldThermOpacity = outdoorThermometerOpacity;
		        outdoorThermometerOpacity = (int)listing.Slider(outdoorThermometerOpacity, 1f, 100f);
		        if (oldThermOpacity != outdoorThermometerOpacity) ResetAll();
		        
		        listing.CheckboxLabeled(
		            "FALCHM.ThermometerFixed".Translate(),
		            ref outdoorThermometerFixed,
		            "FALCHM.ThermometerFixedDesc".Translate(new NamedArgument(_defaults.outdoorThermometerFixed, "default")));

		        if (!outdoorThermometerFixed)
		        {
		            listing.Label("FALCHM.ThermometerRight".Translate() + ": " + outdoorThermometerRight.ToString("F0"),-1f,
			            (TipSignal)"FALCHM.ThermometerRightDesc".Translate(new NamedArgument(8f + boxSize, "default")));
		            outdoorThermometerRight = listing.Slider(outdoorThermometerRight, 0f, 4000f);

		            listing.Label("FALCHM.ThermometerTop".Translate() + ": " + outdoorThermometerTop.ToString("F0"), -1f,
			            (TipSignal)"FALCHM.ThermometerTopDesc".Translate(new NamedArgument(8f, "default")));
		            outdoorThermometerTop = listing.Slider(outdoorThermometerTop, 0f, 4000f);
		        }
		    }

		    listing.Gap(12f);

		    // Show temperature over rooms
		    bool oldShowTemperatureOverRooms = showTemperatureOverRooms;
		    listing.CheckboxLabeled(
		        "FALCHM.ShowTemperatureOverRooms".Translate(),
		        ref showTemperatureOverRooms,
		        "FALCHM.ShowTemperatureOverRoomsDesc".Translate(new NamedArgument(_defaults.showTemperatureOverRooms, "default")));
		    if (oldShowTemperatureOverRooms != showTemperatureOverRooms) ResetAll();
		    
		    listing.Gap(8f);
		    
            listing.NewColumn(); // -------------- NEW COLUMN -----------------------------------
		    
		    // Gradient Hue Settings
		    var (mappedRange, minComfortTemp, maxComfortTemp) = HeatMapHelper.GetComfortTemperatureRanges();
		    // Log.Message($"mappedRange: {mappedRange.ToString()} minComfortTemp: {minComfortTemp} maxComfortTemp: {maxComfortTemp}");
    
		    for (int i = 0; i < gradientSteps; i++)
		    {
			    listing.Label($"FALCHM.GradientHue".Translate(new NamedArgument(i, "index")) + ": " + gradientHue[i].ToString("F0") + "°", -1f,
				    (TipSignal)$"FALCHM.GradientHueDesc".Translate(
					    new NamedArgument(240f - 60f * i, "default"),
					    new NamedArgument(mappedRange.min, "min"),
					    new NamedArgument(mappedRange.max, "max"),
					    new NamedArgument(minComfortTemp, "comfortMin"),
					    new NamedArgument(maxComfortTemp, "comfortMax")));
			    
			    float oldHue = gradientHue[i];
			    gradientHue[i] = listing.Slider(gradientHue[i], 0f, 360f);
			    if (oldHue != gradientHue[i]) ResetAll();
		    }

		    listing.Gap(16f);

		    // Custom Range Settings
		    bool oldUseCustomRange = useCustomRange;
		    listing.CheckboxLabeled(
		        "FALCHM.UseCustomeRange".Translate(),
		        ref useCustomRange,
		        "FALCHM.UseCustomeRangeDesc".Translate(new NamedArgument(_defaults.useCustomRange, "default")));
		    if (oldUseCustomRange != useCustomRange) ResetAll();

		    if (useCustomRange)
		    {
		        listing.Gap(8f);
		        
		        // Temperature conversion helpers
		        int minRangeDisplay = (int)GenTemperature.CelsiusTo(customRangeMin, Prefs.TemperatureMode);
		        int maxRangeDisplay = (int)GenTemperature.CelsiusTo(customRangeMax, Prefs.TemperatureMode);
		        int minComfortDisplay = (int)GenTemperature.CelsiusTo(customRangeComfortMin, Prefs.TemperatureMode);
		        int maxComfortDisplay = (int)GenTemperature.CelsiusTo(customRangeComfortMax, Prefs.TemperatureMode);

		        // int minValidTemp = (int)GenTemperature.CelsiusTo(-273f, Prefs.TemperatureMode);
		        int minValidTemp = (int)GenTemperature.CelsiusTo(-100f, Prefs.TemperatureMode);
		        int maxValidTemp = (int)GenTemperature.CelsiusTo(200f, Prefs.TemperatureMode);
		        
		        string tempModeString = Prefs.TemperatureMode.ToStringHuman();
		        
		        // Custom range min
		        int oldMinRange = minRangeDisplay;
		        listing.Label($"FALCHM.CustomRangeMin".Translate() + ": " + minRangeDisplay + "° " + tempModeString, -1f,
			        (TipSignal)$"FALCHM.CustomRangeMinDesc".Translate(
				        new NamedArgument($"{mappedRange.min} °{Prefs.TemperatureMode.ToStringHuman()}", "default"))
		        );
		        minRangeDisplay = (int)listing.Slider(minRangeDisplay, 
		            minValidTemp,
		            maxValidTemp);
		        
		        // Custom range max
		        int oldMaxRange = maxRangeDisplay;
		        listing.Label($"FALCHM.CustomRangeMax".Translate() + ": " + maxRangeDisplay + "° " + tempModeString, -1f,
			        (TipSignal)$"FALCHM.CustomRangeMaxDesc".Translate(
				        new NamedArgument($"{mappedRange.max} °{Prefs.TemperatureMode.ToStringHuman()}", "default"))
		        );
		        maxRangeDisplay = (int)listing.Slider(maxRangeDisplay, 
		            minValidTemp,
		            maxValidTemp);

		        // Ensure max > min
		        if (maxRangeDisplay <= minRangeDisplay)
		            maxRangeDisplay = minRangeDisplay + 1;
		        if (minRangeDisplay >= maxRangeDisplay)
		            minRangeDisplay = maxRangeDisplay - 1;

		        // Custom comfort range min
		        int oldMinComfort = minComfortDisplay;
		        listing.Label($"FALCHM.CustomRangeComfortMin".Translate() + ": " + minComfortDisplay + "° " + tempModeString, -1f,
			        (TipSignal)$"FALCHM.CustomRangeComfortMinDesc".Translate(
				        new NamedArgument($"{minComfortTemp} °{Prefs.TemperatureMode.ToStringHuman()}", "default"))
		        );
		        minComfortDisplay = (int)listing.Slider(minComfortDisplay, 
		            minValidTemp,
		            maxValidTemp);

		        // Custom comfort range max
		        int oldMaxComfort = maxComfortDisplay;
		        listing.Label($"FALCHM.CustomRangeComfortMax".Translate() + ": " + maxComfortDisplay + "° " + tempModeString, -1f,
			        (TipSignal)$"FALCHM.CustomRangeComfortMaxDesc".Translate(
				        new NamedArgument($"{maxComfortTemp} °{Prefs.TemperatureMode.ToStringHuman()}", "default"))
		        );
		        maxComfortDisplay = (int)listing.Slider(maxComfortDisplay, 
		            minValidTemp,
		            maxValidTemp);

		        // Convert back to Celsius and update if changed
		        if (oldMinRange != minRangeDisplay)
		        {
		            customRangeMin = ConvertToCelsius(minRangeDisplay);
		            ResetAll();
		        }
		        if (oldMaxRange != maxRangeDisplay)
		        {
		            customRangeMax = ConvertToCelsius(maxRangeDisplay);
		            ResetAll();
		        }
		        if (oldMinComfort != minComfortDisplay)
		        {
		            customRangeComfortMin = ConvertToCelsius(minComfortDisplay);
		            ResetAll();
		        }
		        if (oldMaxComfort != maxComfortDisplay)
		        {
		            customRangeComfortMax = ConvertToCelsius(maxComfortDisplay);
		            ResetAll();
		        }
		    }
		
			listing.End();
		}

        // Helper method for temperature conversion
        private static int ConvertToCelsius(int value)
		{
			switch (Prefs.TemperatureMode)
			{
				default:
				case TemperatureDisplayMode.Celsius:
					return value;
				case TemperatureDisplayMode.Kelvin:
					return value - 273;
				case TemperatureDisplayMode.Fahrenheit:
					return (int)((value - 32) / 1.8f);
			}
		}

		private void ResetAll()
		{
			HeatMap.Instance?.ResetAll();
		}
	}
}