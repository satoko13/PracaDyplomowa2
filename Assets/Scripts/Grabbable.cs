using System;
using UnityEngine;

public class Grabbable : Interactable
{
    private Rigidbody _rigidbody;
    private Collider _collider;

    public Rigidbody Rigidbody => _rigidbody;

    public Collider Collider => _collider;

    private void Awake()
    {
        _rigidbody = GetComponent<Rigidbody>();
        _collider = GetComponentInChildren<Collider>();
    }
}