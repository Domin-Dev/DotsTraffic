
using System;

public static class CustomEditorUtility
{
    public static T[] GetValues<T,K>(K[] collection,Func<K,T> func)
    {
        if(collection != null)
        {
            T[] ts = new T[collection.Length];
            for(int i = 0; i < collection.Length;i++)
                ts[i] = func(collection[i]);
            return ts;
        }
        return null;
    }     
    public static void SetValue<T,K>(K[] collection,Action<K,T> func,T newValue)
    {
        if(collection != null)
        {
            for(int i = 0; i < collection.Length;i++)
                func(collection[i],newValue);
        }
    } 
    public static void SetValue<K>(K[] collection,Action<K> func)
    {
        if(collection != null)
        {
            for(int i = 0; i < collection.Length;i++)
                func(collection[i]);
        }
    } 
}