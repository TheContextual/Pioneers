using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
using Unity.Networking.Transport.Relay;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;


public class RelayController : MonoBehaviour
{

    #region Singleton Pattern
    //singleton pattern
    public static RelayController _instance;

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(this.gameObject);
        }
        else
        {
            _instance = this;
        }
    }
    #endregion

    public delegate void relayCallback(bool success, string joinCode);

    async void Start()
    { 
        await UnityServices.InitializeAsync();
        
        if (!AuthenticationService.Instance.IsSignedIn)
        {
            AuthenticationService.Instance.SignedIn += () =>
            {
                Debug.Log($"Signed into Unity Auth Service (playerID:{AuthenticationService.Instance.PlayerId})");
            };

            await AuthenticationService.Instance.SignInAnonymouslyAsync();
        }
    }

    public async void CreateRelay(relayCallback callback)
    {
        try
        {
            Allocation allocation = await RelayService.Instance.CreateAllocationAsync(4);

            string joinCode = await RelayService.Instance.GetJoinCodeAsync(allocation.AllocationId);
            
            //we can invoke the call back after this await function as that is the only thing that throws exceptions, same with JoinRelay
            callback.Invoke(true, joinCode);

            //Debug.Log(joinCode);

            RelayServerData relayServerData = new RelayServerData(allocation, "dtls");

            NetworkManager.Singleton.GetComponent<UnityTransport>().SetRelayServerData(relayServerData);

            NetworkManager.Singleton.StartHost();
        }
        catch (RelayServiceException e)
        {
            Debug.Log(e);
            callback.Invoke(false, "bungushehehehar");
        }
    }

    public async void JoinRelay(string joinCode, relayCallback callback)
    {
        try
        {
            Debug.Log($"Joining relay with {joinCode}");

            JoinAllocation joinAllocation = await RelayService.Instance.JoinAllocationAsync(joinCode);

            callback.Invoke(true, joinCode);

            RelayServerData relayServerData = new RelayServerData(joinAllocation, "dtls");

            NetworkManager.Singleton.GetComponent<UnityTransport>().SetRelayServerData(relayServerData);

            NetworkManager.Singleton.StartClient();
        }
        catch (RelayServiceException e)
        {
            callback.Invoke(false, "bungushehehehar");
            Debug.Log(e);
        }
    }

    public void CloseRelay()
    {
        NetworkManager.Singleton.Shutdown();
    }
}
