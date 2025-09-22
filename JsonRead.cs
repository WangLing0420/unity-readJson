using System;
using System.Collections.Generic;
using System.Reflection;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

public class JsonRead
{
    public List<T> ReadJson<T>(string json) where T : new()
    {
        List<T> nodeList = new List<T>();
        JArray jsonArray = JArray.Parse(json);

        foreach (JToken item in jsonArray)
        {
            T node = new T(); // 创建泛型类型的实例
            Type type = node.GetType();

            foreach (JProperty property in item.Children<JProperty>())
            {
                string jsonKey = property.Name;
                JToken jsonValue = property.Value;

                foreach (PropertyInfo propInfo in type.GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
                {
                    var jsonPropAttr = propInfo.GetCustomAttribute<JsonPropertyAttribute>();
                    if (jsonPropAttr != null && jsonPropAttr.PropertyName == jsonKey)
                    {
                        // 使用 SetPropertyValue 方法设置属性值
                        SetPropertyValue(node, propInfo, jsonValue);
                        break;
                    }
                }
            }
            nodeList.Add(node);
        }
        return nodeList;
    }

    private void SetPropertyValue<T>(T obj, PropertyInfo propInfo, JToken jsonValue)
    {
        if (obj == null || propInfo == null) { return; }

        // 如果 JSON 值为空或为 Null 类型，则设置属性值为 null
        if (jsonValue == null || jsonValue.Type == JTokenType.Null || string.IsNullOrEmpty(jsonValue.ToString()))
        {
            propInfo.SetValue(obj, null);
            return;
        }

        // 检查是否为数组
        if (propInfo.PropertyType.IsArray)
        {
            // 处理数组
            Type elementType = propInfo.PropertyType.GetElementType();
            JArray array = jsonValue as JArray;
            if (array.Count == 0)
            {
                propInfo.SetValue(obj, null);
            }
            else
            {
                Array targetArray = Array.CreateInstance(elementType, array.Count);
                for (int i = 0; i < array.Count; i++)
                {
                    JToken element = array[i];
                    if (element != null)
                    {
                        targetArray.SetValue(element.ToObject(elementType), i);
                    }
                    else
                    {
                        targetArray.SetValue(GetDefaultValue(elementType), i);
                    }
                }
                propInfo.SetValue(obj, targetArray);
            }
        }
        else if (propInfo.PropertyType == typeof(string))
        {
            // 处理string
            propInfo.SetValue(obj, jsonValue.ToString());
        }
        else
        {
            // 处理other
            propInfo.SetValue(obj, jsonValue.ToObject(propInfo.PropertyType));
        }
    }

    //构建对象默认值
    private object GetDefaultValue(Type type)
    {
        if (type.IsValueType)
        {
            return Activator.CreateInstance(type);
        }
        else
        {
            return null;
        }
    }
}
