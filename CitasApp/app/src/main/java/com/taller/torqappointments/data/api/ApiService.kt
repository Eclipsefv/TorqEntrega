package com.taller.torqappointments.data.api

import retrofit2.Response
import retrofit2.http.*

interface ApiService {

    @POST("request-otp")
    suspend fun requestOtp(
        @Body request: OtpRequest
    ): Response<OtpResponse>

    @POST("verify-otp")
    suspend fun verifyOtp(
        @Body request: VerifyOtpRequest
    ): Response<VerifyOtpResponse>

    @GET("appointments")
    suspend fun getAppointments(
        @Header("Authorization") token: String
    ): Response<List<AppointmentData>>

    @POST("appointments")
    suspend fun createAppointment(
        @Header("Authorization") token: String,
        @Body request: CreateAppointmentRequest
    ): Response<AppointmentData>

    @DELETE("appointments/{id}")
    suspend fun deleteAppointment(
        @Header("Authorization") token: String,
        @Path("id") appointmentId: Int
    ): Response<Unit>

    @GET("appointments/unavailable-times")
    suspend fun getUnavailableTimes(
        @Header("Authorization") token: String,
        @Query("date") date: String
    ): Response<List<String>>
}
