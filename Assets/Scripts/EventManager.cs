using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EventManager : Singleton<EventManager>
{

    private Dictionary<string, Action> m_events;
    private Dictionary<string, Action<Configs.EventParam>> m_eventsWithParams;

    protected EventManager()
    {
        Init();
    }

    private void Init()
    {
        m_events = new Dictionary<string, Action>();
        m_eventsWithParams = new Dictionary<string, Action<Configs.EventParam>>();
    }

    public static void RegisterEvent(string eventName, Action listener)
    {
        if (_instance.m_events == null && _instance.m_eventsWithParams == null)
        {
            _instance.Init();
        }

        if (_instance.m_events.ContainsKey(eventName))
        {
            _instance.m_events[eventName] += listener;
        }
        else
        {
            _instance.m_events.Add(eventName, listener);
        }
    }

    public static void RegisterEvent(string eventName, Action<Configs.EventParam> listener)
    {
        if (_instance.m_events == null && _instance.m_eventsWithParams == null)
        {
            _instance.Init();
        }

        if (_instance.m_eventsWithParams.ContainsKey(eventName))
        {
            _instance.m_eventsWithParams[eventName] += listener;
        }
        else
        {
            _instance.m_eventsWithParams.Add(eventName, listener);
        }
    }


    public static void UnregisterEvent(string eventName, Action listener)
    {
        if (_instance == null) return;

        if (_instance.m_events.ContainsKey(eventName))
        {
            _instance.m_events[eventName] -= listener;
        }
    }

    public static void UnregisterEvent(string eventName, Action<Configs.EventParam> listener)
    {
        if (_instance == null) return;
        if (_instance.m_eventsWithParams.ContainsKey(eventName))
        {
            _instance.m_eventsWithParams[eventName] -= listener;
        }
    }

    public static void TriggerEvent(string eventName)
    {
        Action thisEvent;
        if (_instance.m_events.TryGetValue(eventName, out thisEvent))
        {
            thisEvent.Invoke();
        }
    }

    public static void TriggerEvent(string eventName, Configs.EventParam eventParam)
    {
        Action<Configs.EventParam> thisEvent;
        if (_instance.m_eventsWithParams.TryGetValue(eventName, out thisEvent))
        {
            thisEvent.Invoke(eventParam);
        }
    }
}