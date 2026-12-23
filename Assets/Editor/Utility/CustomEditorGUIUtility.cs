using System;
using System.Linq;
using Unity.Mathematics;
using Unity.VisualScripting;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
public static class CustomEditorGUIUtility
{
    public static bool SingleLineButton(string text,Texture icon)
    {
        return GUILayout.Button(new GUIContent(text,icon), GUILayout.Height(EditorGUIUtility.singleLineHeight));
    }    
    public static Button GetSingleLineButton(string text, Texture icon)
    {
        var button  = new Button() { text = text,iconImage = Background.FromTexture2D((Texture2D)icon)};
        button.style.maxHeight = EditorGUIUtility.singleLineHeight;
        button.style.height = EditorGUIUtility.singleLineHeight;
        return button;
    }   
    public static void ColorField(Color color,Action func)
    {
        Color oldColor = GUI.contentColor;
        GUI.contentColor = color.WithAlpha(1f);
        func();
        GUI.contentColor = oldColor;
    }
    public static void IntSlider<T>(T[] values,string fieldName,Action<T,int> setValue,Func<T,int> getValue,int min,int max)
    {
        var oldValue = GetValue(values,getValue);
        SetValue(values,setValue,oldValue,EditorGUILayout.IntSlider(fieldName,oldValue,min,max));
    }      
    public static void IntSlider(int[] values,string fieldName,Action<int> setValue,int min,int max)
    {
        var oldValue = GetValue(values);
        SetValue(setValue,oldValue,EditorGUILayout.IntSlider(fieldName,oldValue,min,max));
    }   
    public static void FloatField<T>(T[] values,string fieldName,Action<T,float> setValue,Func<T,float> getValue,float min = float.MinValue,float max = float.MaxValue)
    {
        var oldValue = GetValue(values,getValue);
        SetValue(values,setValue,oldValue,math.clamp(EditorGUILayout.DelayedFloatField(fieldName,oldValue),min,max));
    }
    public static void FloatField(float[] values,string fieldName,Action<float> setValue,float min = float.MinValue,float max = float.MaxValue)
    {
        var oldValue = GetValue(values);
        SetValue(setValue,oldValue,math.clamp(EditorGUILayout.DelayedFloatField(fieldName,oldValue),min,max));
    }


    public static bool MixedValue<T>(T[] values,out T result)
    {
        if(values == null || values.Length == 0) 
        {
            result = default;
            return false;
        }
        var value = values[0];
        result = value;
        return !values.All(x => x.Equals(value)); 
    }
    private static K GetValue<T,K>(T[] values,Func<T,K> getValue)
    {
        if(values == null || values.Length == 0) return default;
        K newValue = getValue(values[0]);
        EditorGUI.showMixedValue = !values.All(x => getValue(x).Equals(newValue)); 
        return newValue;
    }    
    private static T GetValue<T>(T[] values)
    {
        if(values == null || values.Length == 0) return default;
        var value = values[0];
        EditorGUI.showMixedValue = !values.All(x => x.Equals(value)); 
        return value;
    }
    private static void SetValue<T,K>(T[] values,Action<T,K> setValue,K oldValue,K newValue)
    {
        if(!newValue.Equals(oldValue))
        {
            foreach(var i in values)
                setValue(i,newValue); 
        }
    }    
    private static void SetValue<K>(Action<K> setValue,K oldValue,K newValue)
    {
        if(!newValue.Equals(oldValue))
            setValue(newValue);      
    }    
}

