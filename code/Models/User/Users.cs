using System;

namespace MyDotnetProject.Models.User;

public class Users
{
    public int Id {set; get;}
    public string name {set; get;} = null!;
    public string email {set; get;} = null!;
    public string password {set; get;} = null!;

    public string role {set; get;} = "user";

    public bool is_active {set; get;} = true;
    public DateTime created_at {set; get;} = DateTime.UtcNow;
    public DateTime updated_at {set; get;} = DateTime.UtcNow;

}
